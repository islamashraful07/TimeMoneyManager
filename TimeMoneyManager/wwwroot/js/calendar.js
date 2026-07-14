/* Calendar page: FullCalendar wired to /Calendar/Events with drag & drop */
(function () {
    "use strict";

    let calendar;

    function toLocalIso(d) {
        // FullCalendar dates → "yyyy-MM-ddTHH:mm:ss" in local time (avoid UTC shifting)
        const pad = n => String(n).padStart(2, "0");
        return d.getFullYear() + "-" + pad(d.getMonth() + 1) + "-" + pad(d.getDate()) +
            "T" + pad(d.getHours()) + ":" + pad(d.getMinutes()) + ":00";
    }

    function onEventMove(info) {
        const props = info.event.extendedProps;
        if (props.source !== "task") { info.revert(); return; }

        let end = info.event.end;
        if (info.event.allDay && end) end = new Date(end.getTime() - 86400000); // FC all-day end is exclusive

        TM.post("/Tasks/Move", {
            id: props.taskId,
            startAt: toLocalIso(info.event.start),
            endAt: end ? toLocalIso(end) : null,
            isAllDay: info.event.allDay
        }).done(function () {
            TM.toast("Task rescheduled ✓");
        }).fail(function () {
            info.revert();
        });
    }

    $(function () {
        const isMobile = window.innerWidth < 768;

        calendar = new FullCalendar.Calendar(document.getElementById("tmCalendar"), {
            initialView: isMobile ? "listWeek" : "dayGridMonth",
            height: "auto",
            headerToolbar: {
                left: "prev,next today",
                center: "title",
                right: isMobile ? "dayGridMonth,listWeek" : "dayGridMonth,timeGridWeek,timeGridDay,listWeek"
            },
            events: "/Calendar/Events",
            editable: true,
            dayMaxEvents: 4,
            nowIndicator: true,
            navLinks: true,
            eventTimeFormat: { hour: "numeric", minute: "2-digit", meridiem: "short" },

            dateClick: function (info) {
                TMTask.openNew({ date: info.dateStr.slice(0, 10), allDay: info.allDay && info.view.type === "dayGridMonth" ? false : info.allDay });
            },

            eventClick: function (info) {
                const props = info.event.extendedProps;
                if (props.source === "google") {
                    if (props.htmlLink) window.open(props.htmlLink, "_blank");
                    return;
                }
                TMTask.openEdit(props.taskId);
            },

            eventDrop: onEventMove,
            eventResize: onEventMove
        });
        calendar.render();

        TMTask.onSaved = function () { calendar.refetchEvents(); };

        $("#btnSyncAll").on("click", function () {
            const $btn = $(this).prop("disabled", true);
            $btn.html('<span class="spinner-border spinner-border-sm me-1"></span>Syncing…');
            TM.post("/Calendar/SyncAllToGoogle")
                .done(function (res) {
                    TM.toast(res.synced + " task(s) pushed to Google Calendar" + (res.failed ? " (" + res.failed + " failed)" : ""), res.failed ? "warning" : "success");
                    calendar.refetchEvents();
                })
                .always(function () {
                    $btn.prop("disabled", false).html('<i class="bi bi-arrow-repeat me-1"></i>Push all tasks to Google');
                });
        });
    });
})();
