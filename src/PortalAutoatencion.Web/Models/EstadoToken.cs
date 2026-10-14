// ============================================================
// EstadoToken
// Resultado de revisar el enlace de recuperación.
// ============================================================

namespace PortalAutoatencion.Web.Models;

public enum EstadoToken
{
    Valido,   // se puede usar
    Vencido,  // pasaron los 15 minutos
    Usado,    // ya se cambió la contraseña con él (o se pidió otro)
    Invalido  // no existe o está mal copiado
}
