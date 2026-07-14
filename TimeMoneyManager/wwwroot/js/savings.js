/* Savings page: goal cards with SVG progress rings + contributions */
(function () {
    "use strict";

    let goalModal, contribModal;
    let goals = [];

    function getGoalModal() {
        if (!goalModal) goalModal = new bootstrap.Modal(document.getElementById("tmGoalModal"));
        return goalModal;
    }
    function getContribModal() {
        if (!contribModal) contribModal = new bootstrap.Modal(document.getElementById("tmContribModal"));
        return contribModal;
    }

    function ring(pct, color) {
        const r = 34, c = 2 * Math.PI * r;
        const off = c * (1 - Math.min(1, pct / 100));
        return '<div class="tm-ring">' +
            '<svg width="84" height="84" viewBox="0 0 84 84">' +
            '<circle cx="42" cy="42" r="' + r + '" fill="none" stroke="#e2e8f0" stroke-width="9"/>' +
            '<circle cx="42" cy="42" r="' + r + '" fill="none" stroke="' + color + '" stroke-width="9" stroke-linecap="round" ' +
            'stroke-dasharray="' + c + '" stroke-dashoffset="' + off + '"/>' +
            "</svg>" +
            '<span class="pct" style="color:' + color + '">' + Math.round(pct) + "%</span></div>";
    }

    function load() {
        $.get("/Savings/List").done(function (res) {
            goals = res;
            const $list = $("#goalList");
            if (!goals.length) {
                $list.html('<div class="col-12"><div class="tm-card"><div class="tm-card-body tm-empty"><i class="bi bi-piggy-bank"></i>No savings goals yet.<br>Create your first goal and start saving!</div></div></div>');
                return;
            }
            $list.html(goals.map(function (g) {
                const pct = g.target > 0 ? (g.saved / g.target * 100) : 0;
                const done = g.saved >= g.target;
                const recent = g.contributions.slice(0, 3).map(function (c) {
                    return '<div class="d-flex justify-content-between align-items-center small py-1 border-bottom border-light">' +
                        '<span class="text-muted">' + new Date(c.date + "T00:00:00").toLocaleDateString(undefined, { month: "short", day: "numeric" }) +
                        (c.note ? " · " + TM.esc(c.note) : "") + "</span>" +
                        '<span class="d-flex align-items-center gap-2"><b>' + TM.fmtMoney(c.amount) + "</b>" +
                        '<i class="bi bi-x-circle text-muted cursor-pointer contrib-del" data-id="' + c.id + '" title="Remove"></i></span></div>';
                }).join("");

                return '<div class="col-md-6 col-xl-4"><div class="tm-card h-100"><div class="tm-card-body">' +
                    '<div class="d-flex gap-3 align-items-center mb-2">' +
                    ring(pct, g.color) +
                    '<div class="flex-grow-1 min-w-0">' +
                    '  <div class="fw-bolder text-truncate">' + TM.esc(g.name) + (done ? " 🏆" : "") + "</div>" +
                    '  <div class="small text-muted"><b style="color:' + g.color + '">' + TM.fmtMoney(g.saved) + "</b> of " + TM.fmtMoney(g.target) + "</div>" +
                    (g.targetDate ? '<div class="small text-muted"><i class="bi bi-flag me-1"></i>' + new Date(g.targetDate + "T00:00:00").toLocaleDateString(undefined, { month: "short", day: "numeric", year: "numeric" }) + "</div>" : "") +
                    "</div></div>" +
                    (recent ? '<div class="mb-2">' + recent + "</div>" : "") +
                    '<div class="d-flex gap-2 mt-2">' +
                    '  <button class="btn btn-tm btn-sm flex-grow-1 goal-contrib" data-id="' + g.id + '"><i class="bi bi-plus-circle me-1"></i>Add money</button>' +
                    '  <button class="btn btn-light btn-sm goal-edit" data-id="' + g.id + '"><i class="bi bi-pencil"></i></button>' +
                    "</div>" +
                    "</div></div></div>";
            }).join(""));
        });
    }

    $(function () {
        $("#btnNewGoal").on("click", function () {
            $("#goalId").val(0);
            $("#tmGoalModalTitle").text("New Goal");
            $("#goalDelete").addClass("d-none");
            $("#goalName").val("");
            $("#goalTarget").val("");
            $("#goalDate").val("");
            $("#goalColor").val("#10b981");
            getGoalModal().show();
        });

        $(document).on("click", ".goal-edit", function () {
            const g = goals.find(x => x.id === $(this).data("id"));
            if (!g) return;
            $("#goalId").val(g.id);
            $("#tmGoalModalTitle").text("Edit Goal");
            $("#goalDelete").removeClass("d-none");
            $("#goalName").val(g.name);
            $("#goalTarget").val(g.target);
            $("#goalDate").val(g.targetDate || "");
            $("#goalColor").val(g.color);
            getGoalModal().show();
        });

        $("#goalSave").on("click", function () {
            const name = $("#goalName").val().trim();
            const target = parseFloat($("#goalTarget").val());
            if (!name) { TM.toast("Please enter a goal name.", "warning"); return; }
            if (!target || target <= 0) { TM.toast("Please enter a valid target amount.", "warning"); return; }
            TM.post("/Savings/Save", {
                id: $("#goalId").val(),
                name: name,
                targetAmount: target,
                targetDate: $("#goalDate").val() || null,
                color: $("#goalColor").val()
            }).done(function () {
                getGoalModal().hide();
                TM.toast("Goal saved ✓");
                load();
            });
        });

        $("#goalDelete").on("click", function () {
            TM.confirm("Delete this goal and its contribution history?", function () {
                TM.post("/Savings/Delete", { id: $("#goalId").val() }).done(function () {
                    getGoalModal().hide();
                    TM.toast("Goal deleted");
                    load();
                });
            });
        });

        $(document).on("click", ".goal-contrib", function () {
            const g = goals.find(x => x.id === $(this).data("id"));
            if (!g) return;
            $("#contribGoalId").val(g.id);
            $("#contribGoalName").text(g.name);
            $("#contribAmount").val("");
            $("#contribNote").val("");
            $("#contribDate").val(new Date().toISOString().slice(0, 10));
            getContribModal().show();
        });

        $("#contribSave").on("click", function () {
            const amount = parseFloat($("#contribAmount").val());
            if (!amount || amount <= 0) { TM.toast("Please enter a valid amount.", "warning"); return; }
            TM.post("/Savings/Contribute", {
                goalId: $("#contribGoalId").val(),
                amount: amount,
                date: $("#contribDate").val(),
                note: $("#contribNote").val()
            }).done(function () {
                getContribModal().hide();
                TM.toast("Contribution added 🎉");
                load();
            });
        });

        $(document).on("click", ".contrib-del", function (e) {
            e.stopPropagation();
            const id = $(this).data("id");
            TM.confirm("Remove this contribution?", function () {
                TM.post("/Savings/DeleteContribution", { id: id }).done(function () {
                    TM.toast("Contribution removed");
                    load();
                });
            });
        });

        load();
    });
})();
