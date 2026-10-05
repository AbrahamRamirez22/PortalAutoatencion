// ============================================================
// login.js
// Botón "Mostrar / Ocultar" de la contraseña.
// ============================================================

const btnVerPassword = document.getElementById("btnVerPassword");
const campoPassword = document.getElementById("Password");

btnVerPassword.addEventListener("click", () => {
    const oculta = campoPassword.type === "password";

    campoPassword.type = oculta ? "text" : "password";
    btnVerPassword.textContent = oculta ? "Ocultar" : "Mostrar";
    btnVerPassword.setAttribute("aria-label", oculta ? "Ocultar contraseña" : "Mostrar contraseña");
});
