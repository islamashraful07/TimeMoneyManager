/* Tasks page: filterable list */
(function () {
    "use strict";

    const prioNames = ["Low", "Medium", "High", "Urgent"];
    let currentFilter = "all";
    let searchTimer;

    function fmtWhen(t) {
        const d = new Date(t.startAt);
        const dateStr = d.toLocaleDateString(undefined, { weekday: "short", month: "short", day: "numeric" });
        if (t.isAllDay) return dateStr + " · All day";
        let s = dateStr + " · " + d.toLocaleTimeString(undefined, { hour: "numeric", minute: "2-digit" });
        if (t.endAt) s += " – " + new Date(t.endAt).toLocaleTimeString(undefined, { hour: "numeric", minute: "2-digit" });
        return s;
    }

    function load() {
        $.get("/Tasks/List", {
            filter: currentFilter,
            search: $("#taskSearch").val(),
            categoryId: $("#taskCatFilter").val() || null
        }).done(function (tasks) {
            const $list = $("#taskList");
            if (!tasks.length) {
                $list.html('<div class="tm-empty"><i class="bi bi-clipboard-check"></i>No tasks here.<br>Click <b>New task</b> to plan something!</div>');
                return;
            }
            $list.html(tasks.map(function (t) {
                const done = t.status === 2;
                const overdue = !done && t.status !== 3 && new Date(t.startAt) < new Date();
                return '<div class="tm-task-row ' + (done ? "tm-task-done" : "") + '">' +
                    '<div class="tm-check task-check ' + (done ? "checked" : "") + '" data-id="' + t.id + '" data-done="' + (done ? 1 : 0) + '"><i class="bi bi-check-lg"></i></div>' +
                    '<div class="tm-disc d-none d-sm-grid" style="background:' + t.categoryColor + '"><i class="bi ' + t.categoryIcon + '"></i></div>' +
                    '<div class="flex-grow-1 min-w-0 cursor-pointer task-open" data-id="' + t.id + '">' +
                    '  <div class="tm-task-title text-truncate">' + TM.esc(t.title) +
                         (t.googleSynced ? ' <i class="bi bi-google text-success" title="Synced to Google Calendar" style="font-size:.75rem"></i>' : "") +
                    "  </div>" +
                    '  <div class="tm-task-sub">' +
                         (overdue ? '<span class="text-danger fw-bold">Overdue · </span>' : "") +
                         fmtWhen(t) + (t.categoryName ? " · " + TM.esc(t.categoryName) : "") +
                    "  </div>" +
                    "</div>" +
                    '<span class="tm-prio tm-prio-' + t.priority + '">' + prioNames[t.priority] + "</span>" +
                    '<button class="btn btn-sm btn-light task-open ms-1" data-id="' + t.id + '" title="Edit"><i class="bi bi-pencil"></i></button>' +
                    "</div>";
            }).join(""));
        });
    }

    $(function () {
        TMTask.onSaved = load;

        $("#taskFilters").on("click", ".tm-pill", function () {
            $("#taskFilters .tm-pill").removeClass("active");
            $(this).addClass("active");
            currentFilter = $(this).data("filter");
            load();
        });

        $("#taskSearch").on("input", function () {
            clearTimeout(searchTimer);
            searchTimer = setTimeout(load, 300);
        });

        $("#taskCatFilter").on("change", load);

        $(document).on("click", ".task-check", function () {
            const $c = $(this);
            const newStatus = $c.data("done") === 1 ? 0 : 2;
            TM.post("/Tasks/SetStatus", { id: $c.data("id"), status: newStatus }).done(load);
        });

        $(document).on("click", ".task-open", function () {
            TMTask.openEdit($(this).data("id"));
        });

        load();
    });
})();
