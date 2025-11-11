using System.ComponentModel.DataAnnotations;

namespace BLL;

public abstract class BaseEntity
{   
    [Key]
    public Guid Id { get; set; } =  Guid.NewGuid();
}