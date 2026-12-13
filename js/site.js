// ==========================================================
// Site interactions: toasts + AJAX add-to-cart
// ==========================================================
(function ($) {
    "use strict";

    function showToast(message, type) {
        var $toast = $(
            '<div class="site-toast site-toast-' + (type || "success") + '" role="status">' +
            '<i class="fa ' + (type === "error" ? "fa-exclamation-circle" : "fa-check-circle") + '"></i>' +
            '<span></span><button type="button" class="site-toast-close" aria-label="Close">&times;</button></div>'
        );
        $toast.find("span").text(message);
        $("#toastContainer").append($toast);
        autoHide($toast);
    }

    function autoHide($toast) {
        setTimeout(function () {
            $toast.addClass("hide");
            setTimeout(function () { $toast.remove(); }, 350);
        }, 4000);
    }

    $(function () {
        $(".site-toast").each(function () { autoHide($(this)); });

        $(document).on("click", ".site-toast-close", function () {
            $(this).closest(".site-toast").remove();
        });

        // Add to cart without page reload (falls back to normal POST if JS is off).
        $(document).on("submit", ".add-to-cart-form", function (e) {
            e.preventDefault();
            var $form = $(this);
            var $btn = $form.find("button").prop("disabled", true);

            $.ajax({
                url: $form.attr("action"),
                type: "POST",
                data: $form.serialize(),
                headers: { "X-Requested-With": "XMLHttpRequest" }
            }).done(function (res) {
                var $count = $("#cartCount");
                $count.text(res.count).toggleClass("d-none", res.count === 0).addClass("bump");
                setTimeout(function () { $count.removeClass("bump"); }, 250);
                showToast(res.message, "success");
            }).fail(function (xhr) {
                var msg = (xhr.responseJSON && xhr.responseJSON.message) || "Could not add item. Please try again.";
                showToast(msg, "error");
            }).always(function () {
                $btn.prop("disabled", false);
            });
        });
    });
})(jQuery);
