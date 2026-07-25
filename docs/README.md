# EntityFramework DataEvent Publisher

A lightweight, extensible library that transforms any Entity Framework Core entity into an event source with minimal configuration. Automatically capture and publish `Create`, `Update`, and `Delete` events as they occur in your database, enabling reactive architectures, audit trails, and real-time data synchronization.

## Overview

**EntityFramework DataEvent Publisher** solves a common problem in modern applications: how to bridge the gap between database changes and event-driven systems. Instead of scattering event publishing logic throughout your application code, this library hooks into Entity Framework Core's change tracking to automatically emit events whenever entities are modified.

### Key Use Cases

- **Event Sourcing**: Build event-driven architectures where database changes trigger downstream processes
- **Audit Trails**: Create immutable records of all entity modifications for compliance and debugging
- **Real-time Synchronization**: Push database changes to other systems (Azure Service Bus, message queues, webhooks, etc.)
- **CQRS Integration**: Easily separate command models (writes) from query models (reads)
- **Change Notifications**: Notify subscribers of data changes in real-time

---

## How It Works

### The Architecture

```
[Entity Framework Core]
		↓
[DataEventDatabaseContext] ← Intercepts SaveChanges()
		↓
[IDataEventEntity Filter] ← Only publishes marked entities
		↓
[IDataEventPublisher] ← Your custom event handler
		↓
[Console | Azure Service Bus | Custom Handler]
```

### The Flow

1. **Your Entity Implements `IDataEventEntity`**
   - Mark which entities should emit events by implementing the interface
   - Implement `GetDataType()` to identify the entity type for runtime decisions

2. **DbContext Inherits `DataEventDatabaseContext`**
   - Your DbContext inherits from `DataEventDatabaseContext` instead of `DbContext`
   - Inject an `IDataEventPublisher` implementation

3. **On `SaveChanges()`, Events Are Published**
   - The `DataEventDatabaseContext` intercepts all entity changes
   - It **filters for the `IDataEventEntity` interface** — only entities implementing this interface are processed
   - For each tracked change, it calls the appropriate publisher method:
	 - `OnDataItemCreated()` for new entities (EntityState.Added)
	 - `OnDataItemUpdated()` for modified entities (EntityState.Modified)
	 - `OnDataItemDeleted()` for deleted entities (EntityState.Deleted)
   - A unique correlation ID is passed for request tracing

4. **Publishers Are Flexible**
   - Your `IDataEventPublisher` implementation decides **what to do** with events
   - Publishers can defer processing until `OnTransactionCompleted()` is called, making the event set **transactional**
   - Publishers have access to `GetDataType()` to make **runtime decisions** about how to handle each entity type

---

## Key Features

### 1. Interface-Based Opt-In Publishing

Only entities that implement `IDataEventEntity` emit events. This makes your intent explicit and improves performance by avoiding unnecessary event publishing for unrelated entities.

```csharp
public interface IDataEventEntity
{
	public string GetDataType();
}
```

### 2. DataEventDatabaseContext Filtering

The core `DataEventDatabaseContext` automatically:
- Intercepts all `SaveChanges()` and `SaveChangesAsync()` calls
- Filters changes by `EntityState` (Added, Modified, Deleted)
- **Checks the `IDataEventEntity` interface** before publishing — only marked entities are processed
- Routes entities to the appropriate publisher method with a correlation ID
- Provides transaction lifecycle callbacks

### 3. Multiple Publisher Implementations

#### ConsoleDataEventPublisher (Development)
Perfect for debugging and development. Logs events to console with formatted output.

**Features:**
- Configurable via flags: `PublishObjectCreated`, `PublishObjectUpdated`, `PublishObjectDeleted`
- JSON serialization of entity data
- Timestamps for each event
- Simple console output for rapid feedback

#### ServiceBusDataEventPublisher (Production)
Publishes to Azure Service Bus topics with transactional support.

**Features:**
- Defers publishing until `OnTransactionCompleted()` is called (transactional semantics)
- Uses entity's `GetDataType()` as message content type for intelligent routing
- Includes correlation ID for request tracing
- Configurable per event type
- Automatic batching support

#### TopicPerTypeServiceBusDataEventPublisher

Advanced variant that routes different entity types to separate topics automatically based on `GetDataType()`.

### 4. Runtime Decision Making via GetDataType()

Publishers can inspect the entity's data type returned by `GetDataType()` and route events accordingly:

```csharp
public async Task OnDataItemCreated(object data, string correlationId)
{
	if (data is IDataEventEntity entity)
	{
		string dataType = entity.GetDataType();

		// Route different entity types to different destinations
		switch (dataType)
		{
			case "Product":
				await PublishToProductTopic(data, correlationId);
				break;
			case "Order":
				await PublishToOrderTopic(data, correlationId);
				break;
			default:
				await PublishToDefaultTopic(data, correlationId);
				break;
		}
	}
}
```

### 5. Transactional Publishing

Publishers can buffer events during the transaction and atomically flush them on successful completion:

- **During SaveChanges()**: Events buffered
- **On successful commit**: `OnTransactionCompleted()` called - events published atomically
- **On failure**: `OnTransactionFailed()` called - buffered events discarded

This ensures consistency between your database and event stream.

---

## Quick Start

### 1. Create Your Entity with IDataEventEntity

```csharp
using Exchange56.EntityFrameworkCore.EventSource.Interfaces;

public class Product : IDataEventEntity
{
	public int Id { get; set; }
	public string Name { get; set; }
	public decimal Price { get; set; }

	public string GetDataType() => "Product";
}
```

### 2. Create Your DbContext Inheriting DataEventDatabaseContext

```csharp
using Exchange56.EntityFrameworkCore.EventSource;
using Exchange56.EntityFrameworkCore.EventSource.Interfaces;
using Microsoft.EntityFrameworkCore;

public class MyDbContext : DataEventDatabaseContext
{
	public DbSet<Product> Products { get; set; }

	public MyDbContext(DbContextOptions options, IDataEventPublisher publisher) 
		: base(options, publisher) { }
}
```

### 3. Register Services in Program.cs

**For Development (Console):**

```csharp
using Exchange56.EntityFrameworkCore.EventSource.Console;

var eventPublisher = new ConsoleDataEventPublisher();
builder.Services.AddSingleton<IDataEventPublisher>(eventPublisher);

builder.Services.AddDbContextFactory<MyDbContext>(options =>
	options.UseInMemoryDatabase("MyDatabase"), 
	ServiceLifetime.Scoped);
```

**For Production (Azure Service Bus):**

```csharp
using Exchange56.EntityFrameworkCore.EventSource.AzureServiceBus;

builder.Services.Configure<ServiceBusDataEventPublisherOptions>(options =>
{
	options.ServieBusConnection = "your-connection-string";
	options.TopicName = "database-events";
});

builder.Services.AddSingleton<IDataEventPublisher>(sp =>
	new ServiceBusDataEventPublisher(...));
```

### 4. Use It - Events Are Automatic

```csharp
public async Task CreateProductAsync()
{
	using var context = _factory.CreateDbContext();

	var product = new Product { Name = "Widget", Price = 29.99m };
	context.Products.Add(product);

	await context.SaveChangesAsync();
	// OnDataItemCreated() + OnTransactionCompleted() called automatically!
}
```

---

## Use Cases

### Event Sourcing
Turn your database into an event source for downstream systems.

### Audit Trails
Automatically record all entity modifications with timestamps and correlation IDs.

### Real-time Synchronization
Push changes to Azure Service Bus, webhooks, or other systems instantly.

### CQRS Pattern
Easily separate command and query sides of your application.

---

## Best Practices

1. **Be Intentional About IDataEventEntity**
   - Only mark entities whose changes should trigger events
   - Not every entity needs to emit events

2. **Implement GetDataType() Meaningfully**
   - Return clear, unambiguous type identifiers
   - Use for publisher routing decisions

3. **Use Publication Flags**
   - Control event publication at runtime
   - Useful for debugging or feature toggles

4. **Implement Transactional Publishers**
   - Buffer events until transaction completes
   - Ensures database and event stream consistency

5. **Use Correlation IDs**
   - Include in downstream messages for tracing
   - Enables end-to-end request tracking

---

## Troubleshooting

**Events not publishing?**
- Verify entity implements `IDataEventEntity`
- Check `IDataEventPublisher` is registered in DI
- Ensure publication flag is enabled
- Confirm `SaveChangesAsync()` is called

**Service Bus not receiving?**
- Verify connection string is valid
- Confirm topic exists and you have permissions
- Check that `OnTransactionCompleted()` is called

---

## License

[Add your license]

---

**Happy event-driven coding!** 🚀
