/* Shared task modal logic — used by the Tasks page and the Calendar page.
   Pages set TMTask.onSaved / TMTask.onDeleted to refresh themselves. */
window.TMTask = (function () {
    "use strict";

    let modal;

    function getModal() {
        if (!modal) modal = new bootstrap.Modal(document.getElementById("tmTaskModal"));
        return modal;
    }

    function toggleTimeFields() {
        const allDay = $("#taskAllDay").is(":checked");
        $(".tm-time-fields").toggle(!allDay);
    }

    function openNew(defaults) {
        defaults = defaults || {};
        $("#tmTaskForm")[0].reset();
        $("#taskId").val(0);
        $("#tmTaskModalTitle").text("New Task");
        $("#tmTaskDelete").addClass("d-none");
        $("#taskDate").val(defaults.date || new Date().toISOString().slice(0, 10));
        $("#taskTime").val(defaults.time || "09:00");
        $("#taskEndTime").val("");
        $("#taskAllDay").prop("checked", !!defaults.allDay);
        $("#taskStatus").val("0");
        $("#taskPriority").val("1");
        $("#taskReminder").val("30");
        toggleTimeFields();
        getModal().show();
    }

    function openEdit(id) {
        $.get("/Tasks/Get", { id: id }).done(function (t) {
            $("#tmTaskForm")[0].reset();
            $("#taskId").val(t.id);
            $("#tmTaskModalTitle").text("Edit Task");
            $("#tmTaskDelete").removeClass("d-none");
            $("#taskTitle").val(t.title);
            $("#taskDescription").val(t.description || "");
            $("#taskDate").val(t.startAt.slice(0, 10));
            $("#taskTime").val(t.startAt.slice(11, 16));
            $("#taskEndTime").val(t.endAt ? t.endAt.slice(11, 16) : "");
            $("#taskAllDay").prop("checked", t.isAllDay);
            $("#taskCategory").val(t.categoryId || "");
            $("#taskPriority").val(String(t.priority));
            $("#taskStatus").val(String(t.status));
            $("#taskReminder").val(String(t.reminderMinutes));
            $("#taskSyncGoogle").prop("checked", t.googleSynced);
            toggleTimeFields();
            getModal().show();
        });
    }

    function save() {
        const title = $("#taskTitle").val().trim();
        if (!title) { TM.toast("Please enter a task title.", "warning"); return; }
        const date = $("#taskDate").val();
        if (!date) { TM.toast("Please pick a date.", "warning"); return; }

        const allDay = $("#taskAllDay").is(":checked");
        const time = allDay ? "00:00" : ($("#taskTime").val() || "09:00");
        const endTime = $("#taskEndTime").val();

        const data = {
            Id: $("#taskId").val(),
            Title: title,
            Description: $("#taskDescription").val(),
            StartAt: date + "T" + time,
            EndAt: (!allDay && endTime) ? date + "T" + endTime : null,
            IsAllDay: allDay,
            Priority: $("#taskPriority").val(),
            Status: $("#taskStatus").val(),
            CategoryId: $("#taskCategory").val() || null,
            ReminderMinutes: $("#taskReminder").val(),
            SyncToGoogle: $("#taskSyncGoogle").length ? $("#taskSyncGoogle").is(":checked") : false
        };

        TM.post("/Tasks/Save", data).done(function (res) {
            getModal().hide();
            TM.toast(res.googleSynced ? "Task saved & synced to Google Calendar ✓" : "Task saved ✓");
            if (TMTask.onSaved) TMTask.onSaved();
        });
    }

    function del() {
        const id = $("#taskId").val();
        TM.confirm("Delete this task?", function () {
            TM.post("/Tasks/Delete", { id: id }).done(function () {
                getModal().hide();
                TM.toast("Task deleted");
                if (TMTask.onDeleted) TMTask.onDeleted();
                else if (TMTask.onSaved) TMTask.onSaved();
            });
        });
    }

    $(function () {
        $("#taskAllDay").on("change", toggleTimeFields);
        $("#tmTaskSave").on("click", save);
        $("#tmTaskDelete").on("click", del);
    });

    return { openNew: openNew, openEdit: openEdit, onSaved: null, onDeleted: null };
})();
