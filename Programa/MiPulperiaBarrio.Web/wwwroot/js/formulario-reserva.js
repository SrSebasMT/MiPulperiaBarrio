jQuery(function ($) {
    const formulario = $("[data-url-sucursales]");
    const producto = formulario.find("#Datos_ProductoId");
    const sucursal = formulario.find("#Datos_SucursalId");
    const estado = formulario.find("#estado-sucursales");
    const guardar = formulario.find("button[type=submit]");
    let solicitud;

    function mostrarEstado(mensaje) {
        estado.text(mensaje).prop("hidden", !mensaje);
    }

    function aplicarSucursales(sucursales, seleccion) {
        sucursal.empty().append(new Option("Seleccioná una sucursal", ""));
        for (const opcion of sucursales) {
            sucursal.append(new Option(`${opcion.nombre} (${opcion.codigo})`, opcion.id));
        }
        if (sucursales.some(opcion => opcion.id === seleccion)) sucursal.val(seleccion);
        sucursal.prop("disabled", sucursales.length === 0);
        guardar.prop("disabled", sucursales.length === 0);
    }

    function cargarSucursales(conservarSeleccion) {
        if (solicitud) solicitud.abort();
        const productoId = producto.val();
        const seleccion = conservarSeleccion ? sucursal.val() : "";
        if (!productoId) {
            aplicarSucursales([], "");
            mostrarEstado("Seleccioná primero un producto.");
            return;
        }

        if (!conservarSeleccion) aplicarSucursales([], "");
        sucursal.prop("disabled", true);
        guardar.prop("disabled", true);
        mostrarEstado("Consultando sucursales…");

        solicitud = $.ajax({
            url: formulario.attr("data-url-sucursales"),
            data: { productoId },
            dataType: "json",
            cache: false,
            timeout: 8000
        }).done(sucursales => {
            aplicarSucursales(sucursales, seleccion);
            mostrarEstado(sucursales.length ? "" : "No hay sucursales disponibles para este producto.");
        }).fail((_, motivo) => {
            if (motivo === "abort") return;
            aplicarSucursales([], "");
            mostrarEstado("No se pudo consultar la disponibilidad. Volvé a seleccionar el producto o recargá la página.");
        }).always(() => {
            solicitud = undefined;
        });
    }

    producto.on("change", () => cargarSucursales(false));
    formulario.on("circuitos-actualizados", () => {
        if (producto.val()) cargarSucursales(true);
    });
});
