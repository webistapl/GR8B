using Gr8B.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gr8B.ViewModels
{
    public class UserVM
    {
        public string Id { get; set; }
        public string Email { get; set; }
        public bool IsActive { get; set; } // Sprawdzamy, czy użytkownik jest aktywny
        public string Role { get; set; } // Rola użytkownika
        public string[] Roles { get; set; } // Lista ról użytkownika
        public string[] AvailableRoles { get; set; } // Dostępne role do przypisania
    }
}
