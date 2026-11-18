// ============================================================
// login.js
// 1. Botón "Mostrar / Ocultar" de la contraseña.
// 2. Carga al ingresar (solo si demora).
// ============================================================

const btnVerPassword = document.getElementById("btnVerPassword");
const campoPassword = document.getElementById("Password");

btnVerPassword.addEventListener("click", () => {
    const oculta = campoPassword.type === "password";

    campoPassword.type = oculta ? "text" : "password";
    btnVerPassword.textContent = oculta ? "Ocultar" : "Mostrar";
    btnVerPassword.setAttribute("aria-label", oculta ? "Ocultar contraseña" : "Mostrar contraseña");
});

// --- Pantalla "Ingresando..." ---
// Al enviar el formulario (con los datos completos) toda la pantalla se vuelve azul.
// Si el ingreso funciona, el portal muestra un check grande (ver _Layout).
// Si pasan 6 s (servidor dormido o mala conexión) se avisa que espere.
(() => {
    // Si se llegó a esta pantalla, el ingreso anterior no terminó: se borra la marca
    try { sessionStorage.removeItem("portal-ingreso"); } catch { }

    const btnIngresar = document.getElementById("btnIngresar");
    if (!btnIngresar) return;   // solo en Login (este archivo también lo usan Restablecer y Cambiar contraseña)

    const formLogin = btnIngresar.form;
    const pantalla = document.getElementById("pantallaIngreso");
    const avisoDemora = document.getElementById("avisoDemora");
    let temporizador = null;

    formLogin.addEventListener("submit", () => {
        // Si faltan datos, la validación detiene el envío: no se muestra la pantalla
        if (window.jQuery && $(formLogin).valid && !$(formLogin).valid()) return;

        try { sessionStorage.setItem("portal-ingreso", "1"); } catch { }
        btnIngresar.disabled = true;
        pantalla.hidden = false;
        temporizador = setTimeout(() => { avisoDemora.hidden = false; }, 6000);
    });

    // Si el usuario vuelve con "Atrás", la pantalla queda como al inicio
    window.addEventListener("pageshow", () => {
        clearTimeout(temporizador);
        btnIngresar.disabled = false;
        pantalla.hidden = true;
        avisoDemora.hidden = true;
    });
})();
