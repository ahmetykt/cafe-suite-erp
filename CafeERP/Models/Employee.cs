using System;
using System.Collections.Generic;

namespace CafeERP.Models;

public partial class Employee
{
    public int EmployeeId { get; set; }

    public string FirstName { get; set; } = null!;

    public string LastName { get; set; } = null!;

    public string Role { get; set; } = null!;

    public string Password { get; set; } = null!;

    public DateOnly? HireDate { get; set; }

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}