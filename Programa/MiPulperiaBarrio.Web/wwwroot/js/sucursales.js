jQuery(function ($) {
    const inventario = "[data-tabla-inventario]";
    const catalogo = "[data-sucursal-catalogo]";
    const formulario = $("[data-url-sucursales]:not([data-url-sucursales=''])");
    if (!window.signalR || (!formulario.length && !$(inventario + "," + catalogo).length)) return;

    const conexion = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/sucursales")
        .withAutomaticReconnect()
        .build();
    let sincronizando = false;
    let sincronizacionPendiente = false;
    let estadoFormulario;

    function actualizar(fila, bloqueada) {
        fila.toggleClass("sucursal-no-disponible", bloqueada);
        fila.find("[data-aviso-sucursal]").prop("hidden", !bloqueada);
        fila.find("[data-existencia-sucursal]").prop("hidden", bloqueada);
    }

    async function aplicarEstado() {
        const estado = await conexion.invoke("ObtenerEstado");
        const noDisponibles = new Set(estado.noDisponibles);
        const pausadas = new Set(estado.pausadas);
        if (formulario.length) {
            const actual = estado.noDisponibles.join(",");
            if (actual !== estadoFormulario) {
                estadoFormulario = actual;
                formulario.trigger("circuitos-actualizados");
            }
            return;
        }

        $(catalogo).each(function () {
            const fila = $(this);
            const id = fila.attr("data-sucursal-catalogo");
            actualizar(fila, noDisponibles.has(id));
            const pausada = pausadas.has(id);
            fila.find("[data-pausa-sucursal] input[name=pausar]").val(String(!pausada));
            fila.find("[data-pausa-sucursal] button").text(pausada ? "Reanudar consultas" : "Pausar consultas");
        });

        const tabla = $(inventario);
        if (!tabla.length) return;

        const bloqueadas = new Set(tabla.attr("data-no-disponibles").split(",").filter(Boolean));
        tabla.find("[data-sucursal-inventario].sucursal-no-disponible").each(function () {
            bloqueadas.add(this.getAttribute("data-sucursal-inventario"));
        });

        tabla.find("[data-sucursal-inventario]").each(function () {
            const fila = $(this);
            if (noDisponibles.has(fila.attr("data-sucursal-inventario"))) actualizar(fila, true);
        });

        if ([...bloqueadas].some(id => !noDisponibles.has(id))) {
            const url = new URL(window.location.href);
            url.searchParams.set("soloTabla", "true");
            const html = await $.ajax({url: url.pathname + url.search, cache: false, timeout: 10000});
            const nueva = $($.parseHTML(html)).filter(inventario);
            if (nueva.length === 1) tabla.replaceWith(nueva);
        }
    }

    async function sincronizar() {
        if (sincronizando) {
            sincronizacionPendiente = true;
            return;
        }

        sincronizando = true;
        try {
            do {
                sincronizacionPendiente = false;
                await aplicarEstado();
            }
            while (sincronizacionPendiente && conexion.state === signalR.HubConnectionState.Connected);
        } catch (error) {
            console.warn("No se pudo actualizar el estado de las sucursales.", error);
        } finally {
            sincronizando = false;
        }
    }

    async function conectar() {
        try {
            await conexion.start();
            await sincronizar();
        } catch {
            window.setTimeout(conectar, 5000);
        }
    }

    conexion.on("CircuitosActualizados", sincronizar);
    conexion.onreconnected(sincronizar);
    conexion.onclose(() => window.setTimeout(conectar, 5000));
    // Recupera avisos perdidos y peticiones fallidas.
    window.setInterval(() => {
        if (conexion.state === signalR.HubConnectionState.Connected) sincronizar();
    }, 5000);
    conectar();
});
