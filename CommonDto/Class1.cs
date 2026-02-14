using System.ComponentModel.DataAnnotations;

namespace CommonDto
{
    public class OrderDto 
    {
        [Required] 
        public string OrderId { get; set; } = string.Empty;

        public AddressDto ShippingAddress { get; set; } = new();

        public List<ItemDto> Items { get; set; } = new();
    }

    public class AddressDto
    {
        [Required, StringLength(5)] 
        public string ZipCode { get; set; } = "";
    }

    public class ItemDto
    {
        [Range(1, 100)] 
        public int Quantity { get; set; }
    }

    public interface IModelValidatable
    {
     
    }
}
