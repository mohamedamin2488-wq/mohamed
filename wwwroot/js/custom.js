// current year in footer
(function () {
    var year = new Date().getFullYear();
    document.querySelectorAll("#displayYear").forEach(function (el) { el.textContent = year; });
})();

// isotope menu filtering
$(window).on('load', function () {
    var $grid = $(".grid");
    if (!$grid.length || typeof $grid.isotope !== "function") return;

    $grid.isotope({
        itemSelector: ".all",
        percentPosition: false,
        masonry: { columnWidth: ".all" }
    });

    $('.filters_menu li').on('click', function () {
        $('.filters_menu li').removeClass('active');
        $(this).addClass('active');
        $grid.isotope({ filter: $(this).attr('data-filter') });
    });
});

// nice select (booking form only)
$(function () {
    if ($.fn.niceSelect) {
        $('select.nice-select').niceSelect();
    }
});

// client section owl carousel
$(function () {
    var $owl = $(".client_owl-carousel");
    if (!$owl.length || !$.fn.owlCarousel) return;
    $owl.owlCarousel({
        loop: $owl.children().length > 2,
        margin: 0,
        dots: false,
        nav: true,
        autoplay: true,
        autoplayHoverPause: true,
        navText: [
            '<i class="fa fa-angle-left" aria-hidden="true"></i>',
            '<i class="fa fa-angle-right" aria-hidden="true"></i>'
        ],
        responsive: { 0: { items: 1 }, 768: { items: 2 }, 1000: { items: 2 } }
    });
});
