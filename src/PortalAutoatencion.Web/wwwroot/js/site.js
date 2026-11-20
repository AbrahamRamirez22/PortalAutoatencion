// ============================================================
// site.js
// Comportamientos comunes del portal.
// ============================================================

// --- Filtros: al cambiar un <select data-autoenvio> se envía el formulario ---
document.querySelectorAll("[data-autoenvio]").forEach((control) => {
    control.addEventListener("change", () => {
        window.mostrarCarga?.();
        control.form.submit();
    });
});

// --- Confirmación: <form data-confirmar="mensaje" data-confirmar-boton="Pausar"> ---
// Antes de enviar el formulario se abre la ventana #modalConfirmar (en _Layout).
// Evita clics por error en acciones como pausar, desactivar, eliminar o aprobar.
(() => {
    const ventana = document.getElementById("modalConfirmar");
    if (!ventana) return;

    const modal = bootstrap.Modal.getOrCreateInstance(ventana);
    const mensaje = document.getElementById("confirmarMensaje");
    const btnAceptar = document.getElementById("confirmarAceptar");
    let formPendiente = null;

    // Se escucha en todo el documento: también funciona en tablas que se recargan solas (Citas)
    document.addEventListener("submit", (evento) => {
        const form = evento.target;
        // Razor siempre escribe los atributos data-*, aunque el valor sea null (queda ""):
        // por eso se revisa que el mensaje no esté vacío (ej. "Activar" no pide confirmación)
        if (!form.matches("form[data-confirmar]") || !form.dataset.confirmar.trim()) return;
        if (form.dataset.confirmado === "si") return;   // ya lo confirmó: se envía normal

        evento.preventDefault();
        formPendiente = form;
        mensaje.textContent = form.dataset.confirmar;
        btnAceptar.textContent = form.dataset.confirmarBoton || "Sí, continuar";
        modal.show();
    });

    btnAceptar.addEventListener("click", () => {
        if (!formPendiente) return;
        btnAceptar.disabled = true;                     // evita doble envío
        formPendiente.dataset.confirmado = "si";
        formPendiente.requestSubmit();
    });

    ventana.addEventListener("hidden.bs.modal", () => {
        formPendiente = null;
        btnAceptar.disabled = false;
    });

    // Si el usuario vuelve con el botón "Atrás", se pide confirmar otra vez
    window.addEventListener("pageshow", () => {
        document.querySelectorAll("form[data-confirmado]").forEach((f) => delete f.dataset.confirmado);
        btnAceptar.disabled = false;
        modal.hide();
    });
})();

// --- Carga entre pantallas ---
// Al hacer clic en un enlace del portal o enviar un formulario, si la siguiente
// pantalla demora más de 0,3 s se muestra #cargaPagina (en _Layout).
// Así el usuario sabe que el portal está trabajando y no hace clic otra vez.
(() => {
    const carga = document.getElementById("cargaPagina");
    if (!carga) return;

    let espera = null;
    let limite = null;

    const ocultar = () => {
        clearTimeout(espera);
        clearTimeout(limite);
        carga.hidden = true;
    };

    const mostrar = () => {
        clearTimeout(espera);
        espera = setTimeout(() => { carga.hidden = false; }, 300);
        limite = setTimeout(ocultar, 20000);   // por seguridad, nunca se queda pegada
    };
    window.mostrarCarga = mostrar;

    // Enlaces: solo los que cambian de pantalla dentro del portal
    document.addEventListener("click", (evento) => {
        const enlace = evento.target.closest("a[href]");
        if (!enlace || evento.defaultPrevented) return;
        if (evento.button !== 0 || evento.ctrlKey || evento.metaKey || evento.shiftKey || evento.altKey) return;
        if (enlace.target && enlace.target !== "_self") return;           // se abre en otra pestaña (ej. PDF)
        if (enlace.hasAttribute("download") || enlace.hasAttribute("data-bs-toggle") || enlace.hasAttribute("data-sin-carga")) return;

        const destino = new URL(enlace.href, location.href);
        if (destino.origin !== location.origin) return;                   // sitio externo
        if (destino.pathname === location.pathname && destino.search === location.search) return;   // misma pantalla (#ancla)

        mostrar();
    });

    // Formularios: se escucha después de la confirmación, así no aparece si el usuario cancela
    document.addEventListener("submit", (evento) => {
        if (evento.defaultPrevented) return;
        const form = evento.target;
        if (form.target && form.target !== "_self") return;
        mostrar();
    });

    // Al volver con "Atrás" la pantalla no debe quedar cargando
    window.addEventListener("pageshow", ocultar);
})();
