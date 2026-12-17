jQuery(function ($) {
    let tabla = $("[data-tabla-reservas]");
    let horaServidor = Number(tabla.attr("data-hora-servidor"));
    let horaMontaje = performance.now();
    let actualizando = false;
    let siguienteConsulta = 0;

    async function actualizarTabla() {
        actualizando = true;
        try {
            const url = new URL(window.location.href);
            url.searchParams.set("soloTabla", "true");
            const html = await $.ajax({ url: url.pathname + url.search, cache: false, timeout: 8000 });
            const nueva = $($.parseHTML(html)).filter("[data-tabla-reservas]");
            if (nueva.length === 1) {
                // Mantiene el tiempo monotono al reemplazar la tabla.
                const ahora = performance.now();
                horaServidor = Math.max(horaServidor + ahora - horaMontaje, Number(nueva.attr("data-hora-servidor")));
                horaMontaje = ahora;
                tabla.replaceWith(nueva);
                tabla = nueva;
            }
        } catch {
            // El proximo intervalo vuelve a consultar.
        } finally {
            siguienteConsulta = performance.now() + 1000;
            actualizando = false;
        }
    }

    function actualizarContadores() {
        const ahora = performance.now();
        let hayVencidas = false;
        tabla.find("[data-vence-en]").each(function () {
            const segundos = Math.ceil((Number(this.dataset.venceEn) - horaServidor - (ahora - horaMontaje)) / 1000);
            if (segundos <= 0) {
                this.textContent = "Esperando cancelación";
                $(this).closest("tr").find("[data-compra-reserva] button").prop("disabled", true);
                hayVencidas = true;
                return;
            }
            const minutos = String(Math.floor(segundos / 60)).padStart(2, "0");
            const resto = String(segundos % 60).padStart(2, "0");
            this.textContent = `Vence en ${minutos}:${resto}`;
        });
        if (hayVencidas && !actualizando && ahora >= siguienteConsulta) actualizarTabla();
    }

    if (!tabla.find("[data-vence-en]").length) return;
    const intervalo = window.setInterval(() => {
        if (tabla.find("[data-vence-en]").length) actualizarContadores();
        else window.clearInterval(intervalo);
    }, 250);
    actualizarContadores();
});
