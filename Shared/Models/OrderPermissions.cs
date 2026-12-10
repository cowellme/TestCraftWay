using Shared.Models;

public enum EmployeeRole
{
    Viewer,
    Operator,
    Supervisor
}

public static class OrderPermissions
{
    public static bool CanChangeStatus(EmployeeRole role, OrderStatus targetStatus) => targetStatus switch
    {
        OrderStatus.Confirmed or OrderStatus.Shipped => role is EmployeeRole.Operator or EmployeeRole.Supervisor,

        OrderStatus.Cancelled => role is EmployeeRole.Supervisor,

        _ => false
    };
}