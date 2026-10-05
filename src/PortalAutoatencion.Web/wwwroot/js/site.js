// ============================================================
// site.js
// Comportamientos comunes del portal.
// ============================================================

// --- Filtros: al cambiar un <select data-autoenvio> se envía el formulario ---
document.querySelectorAll("[data-autoenvio]").forEach((control) => {
    control.addEventListener("change", () => control.form.submit());
});
