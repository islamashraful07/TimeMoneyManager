/* TimeMoney Manager — shared helpers, toasts, notification polling */
(function () {
    "use strict";

    const token = $('input[name="__RequestVerificationToken"]').val();
    $.ajaxSetup({ headers: { "RequestVerificationToken": token } });

    window.TM = {
        currency: $("body").data("currency") || "$",

        fmtMoney: function (v) {
            const n = Number(v) || 0;
            return this.currency + n.toLocaleString("en-US", { minimumFractionDigits: 2, maximumFractionDigits: 2 });
        },

        esc: function (s) {
            return String(s == null ? "" : s)
                .replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;")
                .replace(/"/g, "&quot;").replace(/'/g, "&#39;");
        },

        toast: function (message, type) {
            type = type || "success";
            const icons = { success: "bi-check-circle-fill", error: "bi-x-circle-fill", info: "bi-info-circle-fill", warning: "bi-exclamation-triangle-fill" };
            const colors = { success: "#10b981", error: "#ef4444", info: "#4f46e5", warning: "#f59e0b" };
            const $el = $(
                '<div class="toast align-items-center border-0 show" role="alert" style="border-radius:14px;box-shadow:0 10px 30px -10px rgba(15,23,42,.35);background:#fff">' +
                '  <div class="d-flex">' +
                '    <div class="toast-body d-flex align-items-center gap-2 fw-semibold">' +
                '      <i class="bi ' + (icons[type] || icons.info) + '" style="font-size:1.1rem;color:' + (colors[type] || colors.info) + '"></i>' +
                '      <span>' + TM.esc(message) + "</span>" +
                "    </div>" +
                '    <button type="button" class="btn-close me-2 m-auto" data-bs-dismiss="toast"></button>' +
                "  </div></div>");
            $("#tmToastContainer").append($el);
            const t = new bootstrap.Toast($el[0], { delay: 3500 });
            t.show();
            $el.on("hidden.bs.toast", function () { $el.remove(); });
        },

        post: function (url, data) {
            return $.post(url, data).fail(function (xhr) {
                const msg = (xhr.responseJSON && xhr.responseJSON.message) || "Something went wrong. Please try again.";
                TM.toast(msg, "error");
            });
        },

        confirm: function (message, onYes) {
            if (window.confirm(message)) onYes();
        },

        timeAgo: function (iso) {
            const d = new Date(iso), now = new Date();
            const s = Math.floor((now - d) / 1000);
            if (s < 60) return "just now";
            if (s < 3600) return Math.floor(s / 60) + "m ago";
            if (s < 86400) return Math.floor(s / 3600) + "h ago";
            return d.toLocaleDateString(undefined, { month: "short", day: "numeric" });
        }
    };

    /* ---------- server-side toast (TempData) ---------- */
    const serverToast = $("body").data("toast");
    if (serverToast) TM.toast(serverToast, $("body").data("toast-type") || "info");

    /* ---------- notification center ---------- */
    const notifTypeIcon = { reminder: "bi-alarm", budget: "bi-pie-chart", system: "bi-stars" };
    const notifTypeColor = { reminder: "#4f46e5", budget: "#f59e0b", system: "#10b981" };

    function renderNotifications(items) {
        const $list = $("#tmNotifList");
        if (!items.length) {
            $list.html('<div class="tm-notif-empty text-muted"><i class="bi bi-bell-slash d-block mb-1" style="font-size:1.4rem"></i>No notifications yet</div>');
            return;
        }
        $list.html(items.map(function (n) {
            return '<div class="tm-notif-item ' + (n.isRead ? "" : "unread") + '" data-id="' + n.id + '" data-url="' + TM.esc(n.url || "") + '">' +
                '<div class="tm-disc" style="background:' + (notifTypeColor[n.type] || "#64748b") + ';width:34px;height:34px;flex:0 0 34px;font-size:.9rem">' +
                '<i class="bi ' + (notifTypeIcon[n.type] || "bi-bell") + '"></i></div>' +
                '<div class="flex-grow-1">' +
                '<div class="t">' + TM.esc(n.title) + "</div>" +
                '<div class="m">' + TM.esc(n.message) + "</div>" +
                '<div class="d">' + TM.timeAgo(n.createdAt) + "</div>" +
                "</div></div>";
        }).join(""));
    }

    let lastNotifId = parseInt(localStorage.getItem("tmLastNotifId") || "0", 10);

    function pollNotifications(showBrowser) {
        $.get("/Notifications/Latest", { afterId: lastNotifId }).done(function (res) {
            const $badge = $("#tmNotifBadge");
            if (res.unread > 0) $badge.removeClass("d-none").text(res.unread > 99 ? "99+" : res.unread);
            else $badge.addClass("d-none");
            renderNotifications(res.items);

            if (showBrowser && res.fresh && res.fresh.length && "Notification" in window && Notification.permission === "granted") {
                res.fresh.slice(0, 3).forEach(function (n) {
                    try { new Notification(n.title, { body: n.message, icon: undefined }); } catch (e) { /* ignore */ }
                });
            }
            if (res.maxId > lastNotifId) {
                lastNotifId = res.maxId;
                localStorage.setItem("tmLastNotifId", String(lastNotifId));
            }
        });
    }

    $(function () {
        // ask for browser notification permission once, after a friendly delay
        if ("Notification" in window && Notification.permission === "default") {
            setTimeout(function () { Notification.requestPermission(); }, 4000);
        }

        pollNotifications(false);
        setInterval(function () { pollNotifications(true); }, 30000);

        $(document).on("click", ".tm-notif-item", function () {
            const id = $(this).data("id"), url = $(this).data("url");
            const $item = $(this);
            TM.post("/Notifications/MarkRead", { id: id }).done(function () {
                $item.removeClass("unread");
                pollNotifications(false);
                if (url) window.location.href = url;
            });
        });

        $("#tmMarkAllRead").on("click", function (e) {
            e.preventDefault(); e.stopPropagation();
            TM.post("/Notifications/MarkAllRead").done(function () { pollNotifications(false); });
        });
    });
})();
