/* Routines page: recurring task templates with weekday picker */
(function () {
    "use strict";

    const dayNames = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];
    const prioNames = ["Low", "Medium", "High", "Urgent"];
    let routines = [];
    let modal;

    function getModal() {
        if (!modal) modal = new bootstrap.Modal(document.getElementById("tmRoutineModal"));
        return modal;
    }

    function daysLabel(mask) {
        if (mask === 127) return "Every day";
        if (mask === 62) return "Weekdays (Mon–Fri)";
        if (mask === 65) return "Weekends";
        const parts = [];
        for (let i = 0; i < 7; i++) if (mask & (1 << i)) parts.push(dayNames[i]);
        return parts.join(", ");
    }

    function fmtTime(hhmm) {
        const d = new Date("2000-01-01T" + hhmm + ":00");
        return d.toLocaleTimeString(undefined, { hour: "numeric", minute: "2-digit" });
    }

    function load() {
        $.get("/Routines/List").done(function (res) {
            routines = res;
            const $list = $("#routineList");
            if (!routines.length) {
                $list.html('<div class="col-12"><div class="tm-card"><div class="tm-card-body tm-empty"><i class="bi bi-arrow-repeat"></i>No routines yet.<br>Add habits like “Morning workout, Mon–Fri at 7:00” and they’ll appear on your calendar automatically.</div></div></div>');
                return;
            }
            $list.html(routines.map(function (r) {
                return '<div class="col-md-6 col-xl-4"><div class="tm-card h-100 ' + (r.isActive ? "" : "opacity-50") + '"><div class="tm-card-body">' +
                    '<div class="d-flex align-items-center gap-2 mb-2">' +
                    '  <div class="tm-disc" style="background:' + r.categoryColor + '"><i class="bi ' + r.categoryIcon + '"></i></div>' +
                    '  <div class="flex-grow-1 min-w-0">' +
                    '    <div class="fw-bolder text-truncate">' + TM.esc(r.name) + "</div>" +
                    '    <div class="small text-muted">' + fmtTime(r.timeOfDay) + (r.durationMinutes ? " · " + r.durationMinutes + " min" : "") + "</div>" +
                    "  </div>" +
                    '  <span class="tm-prio tm-prio-' + r.priority + '">' + prioNames[r.priority] + "</span>" +
                    "</div>" +
                    '<div class="small fw-semibold mb-3" style="color:var(--tm-primary)"><i class="bi bi-arrow-repeat me-1"></i>' + daysLabel(r.daysOfWeek) + "</div>" +
                    '<div class="d-flex gap-2">' +
                    '  <button class="btn btn-sm ' + (r.isActive ? "btn-tm-soft" : "btn-tm") + ' flex-grow-1 rt-toggle" data-id="' + r.id + '">' +
                         (r.isActive ? '<i class="bi bi-pause-circle me-1"></i>Pause' : '<i class="bi bi-play-circle me-1"></i>Resume') + "</button>" +
                    '  <button class="btn btn-light btn-sm rt-edit" data-id="' + r.id + '"><i class="bi bi-pencil"></i></button>' +
                    "</div>" +
                    "</div></div></div>";
            }).join(""));
        });
    }

    function getMask() {
        let mask = 0;
        $(".rt-day.active").each(function () { mask |= 1 << $(this).data("bit"); });
        return mask;
    }

    function setMask(mask) {
        $(".rt-day").each(function () {
            $(this).toggleClass("active", !!(mask & (1 << $(this).data("bit"))));
        });
    }

    $(function () {
        $("#rtDays").on("click", ".rt-day", function () { $(this).toggleClass("active"); });

        $("#btnNewRoutine").on("click", function () {
            $("#rtId").val(0);
            $("#tmRoutineModalTitle").text("New Routine");
            $("#rtDelete").addClass("d-none");
            $("#rtName").val("");
            $("#rtTime").val("09:00");
            $("#rtDuration").val("30");
            $("#rtReminder").val("30");
            $("#rtCategory").val("");
            $("#rtPriority").val("1");
            setMask(62); // Mon–Fri
            getModal().show();
        });

        $(document).on("click", ".rt-edit", function () {
            const r = routines.find(x => x.id === $(this).data("id"));
            if (!r) return;
            $("#rtId").val(r.id);
            $("#tmRoutineModalTitle").text("Edit Routine");
            $("#rtDelete").removeClass("d-none");
            $("#rtName").val(r.name);
            $("#rtTime").val(r.timeOfDay);
            $("#rtDuration").val(String(r.durationMinutes));
            $("#rtReminder").val(String(r.reminderMinutes));
            $("#rtCategory").val(r.categoryId || "");
            $("#rtPriority").val(String(r.priority));
            setMask(r.daysOfWeek);
            getModal().show();
        });

        $("#rtSave").on("click", function () {
            const name = $("#rtName").val().trim();
            const mask = getMask();
            if (!name) { TM.toast("Please enter a routine name.", "warning"); return; }
            if (!mask) { TM.toast("Pick at least one day of the week.", "warning"); return; }
            TM.post("/Routines/Save", {
                Id: $("#rtId").val(),
                Name: name,
                TimeOfDay: $("#rtTime").val() || "09:00",
                DurationMinutes: $("#rtDuration").val(),
                DaysOfWeek: mask,
                CategoryId: $("#rtCategory").val() || null,
                Priority: $("#rtPriority").val(),
                ReminderMinutes: $("#rtReminder").val(),
                IsActive: true
            }).done(function () {
                getModal().hide();
                TM.toast("Routine saved — tasks generated for the next 7 days ✓");
                load();
            });
        });

        $("#rtDelete").on("click", function () {
            TM.confirm("Delete this routine? Future auto-generated tasks will be removed (completed ones stay).", function () {
                TM.post("/Routines/Delete", { id: $("#rtId").val() }).done(function () {
                    getModal().hide();
                    TM.toast("Routine deleted");
                    load();
                });
            });
        });

        $(document).on("click", ".rt-toggle", function () {
            TM.post("/Routines/ToggleActive", { id: $(this).data("id") }).done(function (res) {
                TM.toast(res.isActive ? "Routine resumed ✓" : "Routine paused — future tasks removed");
                load();
            });
        });

        load();
    });
})();
