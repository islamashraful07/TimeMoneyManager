using System.ComponentModel.DataAnnotations;

namespace TimeMoneyManager.Models;

public class Category
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    public CategoryKind Kind { get; set; }

    /// <summary>Hex color, e.g. #6366f1</summary>
    [StringLength(9)]
    public string Color { get; set; } = "#6366f1";

    /// <summary>Bootstrap Icons class, e.g. bi-briefcase</summary>
    [StringLength(60)]
    public string Icon { get; set; } = "bi-tag";
}
