(function () {
    "use strict";

    var body = document.body;
    var toggle = document.getElementById("menuToggle");
    var closeBtn = document.getElementById("sidebarClose");
    var overlay = document.getElementById("sidebarOverlay");

    function openSidebar() {
        body.classList.add("sidebar-open");
    }

    function closeSidebar() {
        body.classList.remove("sidebar-open");
    }

    if (toggle) toggle.addEventListener("click", openSidebar);
    if (closeBtn) closeBtn.addEventListener("click", closeSidebar);
    if (overlay) overlay.addEventListener("click", closeSidebar);

    document.querySelectorAll(".sidebar a").forEach(function (link) {
        link.addEventListener("click", closeSidebar);
    });

    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape") closeSidebar();
    });

    window.addEventListener("resize", function () {
        if (window.innerWidth > 1024) closeSidebar();
    });

    // Animate the dashboard numbers when they enter the page.
    var reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    document.querySelectorAll("[data-count]").forEach(function (el) {
        var target = parseInt(el.getAttribute("data-count"), 10);
        if (isNaN(target)) return;

        if (reduceMotion || target === 0) {
            el.textContent = String(target);
            return;
        }

        var duration = 850;
        var start = null;

        function tick(now) {
            if (start === null) start = now;
            var progress = Math.min(1, (now - start) / duration);
            var eased = 1 - Math.pow(1 - progress, 3);
            el.textContent = String(Math.round(target * eased));
            if (progress < 1) requestAnimationFrame(tick);
        }

        requestAnimationFrame(tick);
    });

    // Use a styled confirmation dialog for delete actions instead of window.confirm.
    var confirmDialog = document.getElementById("confirmDialog");
    var confirmText = document.getElementById("confirmText");
    var pendingForm = null;

    document.addEventListener("submit", function (event) {
        var form = event.target;
        if (!form || form.tagName !== "FORM") return;

        var message = form.getAttribute("data-confirm");
        if (!message || form.dataset.confirmed === "1") return;

        event.preventDefault();

        if (!confirmDialog || typeof confirmDialog.showModal !== "function") {
            if (window.confirm(message)) {
                form.dataset.confirmed = "1";
                form.submit();
            }
            return;
        }

        pendingForm = form;
        if (confirmText) confirmText.textContent = message;
        confirmDialog.returnValue = "";
        confirmDialog.showModal();
    });

    if (confirmDialog) {
        confirmDialog.addEventListener("close", function () {
            if (confirmDialog.returnValue === "confirm" && pendingForm) {
                var form = pendingForm;
                pendingForm = null;
                form.dataset.confirmed = "1";
                if (typeof form.requestSubmit === "function") form.requestSubmit();
                else form.submit();
            } else {
                pendingForm = null;
            }
        });
    }
})();
