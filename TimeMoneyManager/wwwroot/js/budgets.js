/* Budgets page: month navigation + budget cards with progress */
(function () {
    "use strict";

    let current = new Date();
    current.setDate(1);
    let modal;

    function getModal() {
        if (!modal) modal = new bootstrap.Modal(document.getElementById("tmBudgetModal"));
        return modal;
    }

    function monthLabel() {
        return current.toLocaleDateString(undefined, { month: "long", year: "numeric" });
    }

    function load() {
        $("#bgMonthLabel").text(monthLabel());
        $.get("/Budgets/List", { year: current.getFullYear(), month: current.getMonth() + 1 }).done(function (budgets) {
            const $list = $("#budgetList");
            if (!budgets.length) {
                $list.html('<div class="col-12"><div class="tm-card"><div class="tm-card-body tm-empty"><i class="bi bi-pie-chart"></i>No budgets for ' + monthLabel() + '.<br>Create one or copy last month’s budgets.</div></div></div>');
                return;
            }
            $list.html(budgets.map(function (b) {
                const pct = b.limit > 0 ? Math.min(100, Math.round(b.spent / b.limit * 100)) : 0;
                const over = b.spent > b.limit;
                return '<div class="col-md-6 col-xl-4">' +
                    '<div class="tm-card h-100 cursor-pointer budget-open" data-id="' + b.id + '" data-category="' + b.categoryId + '" data-limit="' + b.limit + '">' +
                    '<div class="tm-card-body">' +
                    '  <div class="d-flex align-items-center gap-2 mb-3">' +
                    '    <div class="tm-disc" style="background:' + b.categoryColor + '"><i class="bi ' + b.categoryIcon + '"></i></div>' +
                    '    <div class="flex-grow-1"><div class="fw-bolder">' + TM.esc(b.categoryName) + "</div>" +
                    '    <div class="text-muted small">' + TM.fmtMoney(b.spent) + " of " + TM.fmtMoney(b.limit) + "</div></div>" +
                    '    <span class="fw-bolder fs-5 ' + (over ? "text-danger" : "") + '">' + pct + "%</span>" +
                    "  </div>" +
                    '  <div class="tm-progress mb-2"><div style="width:' + pct + '%;background:' + (over ? "#ef4444" : b.categoryColor) + '"></div></div>' +
                    '  <div class="small fw-semibold ' + (over ? "text-danger" : "text-muted") + '">' +
                         (over ? '<i class="bi bi-exclamation-triangle-fill me-1"></i>Over budget by ' + TM.fmtMoney(b.spent - b.limit)
                               : TM.fmtMoney(b.remaining) + " left to spend") +
                    "  </div>" +
                    "</div></div></div>";
            }).join(""));
        });
    }

    function openNew() {
        $("#bgId").val(0);
        $("#tmBudgetModalTitle").text("New Budget — " + monthLabel());
        $("#bgDelete").addClass("d-none");
        $("#bgLimit").val("");
        $("#bgCategory").prop("disabled", false);
        getModal().show();
    }

    function openEdit(id, categoryId, limit) {
        $("#bgId").val(id);
        $("#tmBudgetModalTitle").text("Edit Budget — " + monthLabel());
        $("#bgDelete").removeClass("d-none");
        $("#bgLimit").val(limit);
        $("#bgCategory").val(String(categoryId)).prop("disabled", false);
        getModal().show();
    }

    $(function () {
        $("#bgPrevMonth").on("click", function () { current.setMonth(current.getMonth() - 1); load(); });
        $("#bgNextMonth").on("click", function () { current.setMonth(current.getMonth() + 1); load(); });
        $("#btnNewBudget").on("click", openNew);

        $(document).on("click", ".budget-open", function () {
            openEdit($(this).data("id"), $(this).data("category"), $(this).data("limit"));
        });

        $("#bgSave").on("click", function () {
            const limit = parseFloat($("#bgLimit").val());
            if (!limit || limit <= 0) { TM.toast("Please enter a valid limit.", "warning"); return; }
            TM.post("/Budgets/Save", {
                id: $("#bgId").val(),
                categoryId: $("#bgCategory").val(),
                year: current.getFullYear(),
                month: current.getMonth() + 1,
                limitAmount: limit
            }).done(function () {
                getModal().hide();
                TM.toast("Budget saved ✓");
                load();
            });
        });

        $("#bgDelete").on("click", function () {
            TM.confirm("Delete this budget?", function () {
                TM.post("/Budgets/Delete", { id: $("#bgId").val() }).done(function () {
                    getModal().hide();
                    TM.toast("Budget deleted");
                    load();
                });
            });
        });

        $("#btnCopyPrev").on("click", function () {
            TM.post("/Budgets/CopyPrevious", { year: current.getFullYear(), month: current.getMonth() + 1 })
                .done(function (res) {
                    TM.toast(res.copied + " budget(s) copied from last month");
                    load();
                });
        });

        load();
    });
})();
