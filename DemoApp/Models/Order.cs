using Exchange56.EntityFrameworkCore.EventSource.Interfaces;

namespace DemoApp.Models
{
    public class Order : IDataEventEntity
    {
        public int Id { get; set; }
        public string OrderNumber { get { return Id.ToString(); } }
        public DateTime OrderDate { get; set; } = DateTime.Now;
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = "Pending";
        public int ProductId { get; set; }
        public int Quantity { get; set; }

        public string GetDataType()
        {
            return nameof(Order);
        }
    }
}
