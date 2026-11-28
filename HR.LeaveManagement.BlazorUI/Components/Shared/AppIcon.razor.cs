using HR.LeaveManagement.BlazorUI.Models;
using Microsoft.AspNetCore.Components;

namespace HR.LeaveManagement.BlazorUI.Components.Shared;

public partial class AppIcon : ComponentBase
{
    [Parameter] public string Name { get; set; } = "";
    private string Path => Name switch
    {
        "dashboard" => "M3 3h7v7H3zM14 3h7v7h-7zM3 14h7v7H3zM14 14h7v7h-7z",
        "users" => "M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8M22 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75",
        "calendar" => "M4 5h16v16H4zM16 3v4M8 3v4M4 11h16M8 15h2M14 15h2",
        "layers" => "m12 3 10 5-10 5L2 8l10-5ZM2 12l10 5 10-5M2 16l10 5 10-5",
        "requests" => "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8l-6-6ZM14 2v6h6M8 13h8M8 17h5",
        "plus" => "M12 5v14M5 12h14",
        "search" => "M21 21l-5-5M10.5 17a6.5 6.5 0 1 0 0-13 6.5 6.5 0 0 0 0 13",
        "edit" => "m16 3 5 5L8 21H3v-5L16 3ZM14 5l5 5",
        "trash" => "M3 6h18M9 6V3h6v3M5 6l1 15h12l1-15M10 10v7M14 10v7",
        "logout" => "M9 21H4V3h5M13 8l5 4-5 4M8 12h13",
        "arrow" => "M5 12h14M13 6l6 6-6 6",
        "check" => "m5 12 4 4L19 6",
        "close" => "m6 6 12 12M6 18 18 6",
        "menu" => "M3 6h18M3 12h18M3 18h18",
        "shield" => "m12 2 9 4v6c0 5-9 10-9 10S3 17 3 12V6l9-4ZM8 12l3 3 5-6",
        "clock" => "M12 22a10 10 0 1 0 0-20 10 10 0 0 0 0 20M12 6v6l4 2",
        "alert" => "M12 3 2 21h20L12 3ZM12 9v5M12 17h.01",
        _ => "M12 5v14M5 12h14"
    };
}
