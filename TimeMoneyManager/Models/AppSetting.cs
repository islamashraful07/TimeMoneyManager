using System.ComponentModel.DataAnnotations;

namespace TimeMoneyManager.Models;

public class AppSetting
{
    [Key, StringLength(60)]
    public string Key { get; set; } = string.Empty;

    [StringLength(500)]
    public string Value { get; set; } = string.Empty;
}
