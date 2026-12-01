// hangi sayfadaysak menude o link aktif gorunsun
$(document).ready(function () {
    var sayfa = window.location.pathname.toLowerCase();

    $(".nav-link").each(function () {
        var link = $(this).attr("href").toLowerCase();
        if (link == sayfa) {
            $(this).addClass("active");
        }
    });
});
