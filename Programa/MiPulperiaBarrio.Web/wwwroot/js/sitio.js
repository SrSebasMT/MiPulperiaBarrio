jQuery(function ($) {
    const toggle = $(".mobile-toggle");
    const navigation = $("#navegacion");
    const mobile = window.matchMedia("(max-width: 740px)");

    function showNavigation(visible) {
        navigation.prop("hidden", !visible);
        toggle.attr("aria-expanded", String(visible));
    }

    function syncNavigation() {
        showNavigation(!mobile.matches);
    }

    syncNavigation();
    mobile.addEventListener("change", syncNavigation);
    toggle.on("click", function () {
        showNavigation(navigation.prop("hidden"));
    });

    $(document).on("submit", "form[data-confirm]", function (event) {
        if (!window.confirm($(this).data("confirm"))) event.preventDefault();
    });
});
