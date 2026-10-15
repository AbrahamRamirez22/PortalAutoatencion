// ============================================================
// Perfiles
// Los 3 perfiles del sistema, con el mismo texto que guarda la
// BD (UsuarioPortal.Perfil, CHECK: Administrador, Operador, Cliente).
// Se usan como texto fijo para no escribirlos a mano en cada lugar.
// ============================================================

namespace PortalAutoatencion.Web.Models;

public static class Perfiles
{
    // --- Valor guardado en la BD y en la sesión ---
    public const string Administrador = "Administrador";
    public const string OperadorAlmacen = "Operador";
    public const string Cliente = "Cliente";

    // --- Nombre completo para mostrar en pantalla ---
    public static string Nombre(string? perfil) => perfil switch
    {
        Administrador => "Administrador de Operaciones",
        OperadorAlmacen => "Operador de Almacén",
        Cliente => "Cliente Depositante",
        _ => perfil ?? ""
    };
}
