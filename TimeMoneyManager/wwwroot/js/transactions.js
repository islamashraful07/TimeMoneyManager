/* Transactions page: month navigation, filters, CRUD modal */
(function () {
    "use strict";

    let current = new Date();
    current.setDate(1);
    let typeFilter = "";
    let searchTimer;
    let modal;
    let txType = 1; // 0 income, 1 expense

    function getModal() {
        if (!modal) modal = new bootstrap.Modal(document.getElementById("tmTxModal"));
        return modal;
    }

    function monthLabel() {
        return current.toLocaleDateString(undefined, { month: "long", year: "numeric" });
    }

    function setType(t) {
        txType = t;
        $("#txTypeExpense").toggleClass("active-expense", t === 1);
        $("#txTypeIncome").toggleClass("active-income", t === 0);
        $("#txCategoryExpense").toggleClass("d-none", t !== 1);
        $("#txCategoryIncome").toggleClass("d-none", t !== 0);
    }

    function load() {
        $("#txMonthLabel").text(monthLabel());
        $.get("/Transactions/List", {
            year: current.getFullYear(),
            month: current.getMonth() + 1,
            type: typeFilter,
            search: $("#txSearch").val()
        }).done(function (res) {
            $("#txSumIncome").text(TM.fmtMoney(res.income));
            $("#txSumExpense").text(TM.fmtMoney(res.expense));
            $("#txSumBalance").text(TM.fmtMoney(res.balance)).toggleClass("text-danger", res.balance < 0);

            const $list = $("#txList");
            if (!res.items.length) {
                $list.html('<tr><td colspan="6" class="tm-empty"><i class="bi bi-wallet2"></i>No transactions for ' + monthLabel() + ".</td></tr>");
                return;
            }
            $list.html(res.items.map(function (t) {
                const isIncome = t.type === 0;
                const d = new Date(t.date + "T00:00:00");
                return '<tr class="cursor-pointer tx-open" data-id="' + t.id + '">' +
                    '<td><div class="d-flex align-items-center gap-2">' +
                    '  <div class="tm-disc" style="background:' + t.categoryColor + ';width:34px;height:34px;flex:0 0 34px;font-size:.9rem"><i class="bi ' + t.categoryIcon + '"></i></div>' +
                    '  <div><div class="fw-bold small">' + TM.esc(t.categoryName) + "</div>" +
                    '  <div class="text-muted d-md-none" style="font-size:.72rem">' + d.toLocaleDateString(undefined, { month: "short", day: "numeric" }) + (t.note ? " · " + TM.esc(t.note) : "") + "</div></div>" +
                    "</div></td>" +
                    '<td class="d-none d-md-table-cell text-muted small">' + TM.esc(t.note || "—") + "</td>" +
                    '<td class="d-none d-md-table-cell small fw-semibold">' + d.toLocaleDateString(undefined, { weekday: "short", month: "short", day: "numeric" }) + "</td>" +
                    '<td class="d-none d-md-table-cell small text-muted">' + TM.esc(t.paymentMethod || "—") + "</td>" +
                    '<td class="text-end ' + (isIncome ? "tm-amount-in" : "tm-amount-out") + '">' + (isIncome ? "+" : "−") + TM.fmtMoney(t.amount) + "</td>" +
                    '<td class="text-end" style="width:40px"><i class="bi bi-chevron-right text-muted"></i></td>' +
                    "</tr>";
            }).join(""));
            $list.data("items", res.items);
        });
    }

    function openNew() {
        $("#txId").val(0);
        $("#tmTxModalTitle").text("Add Transaction");
        $("#txDelete").addClass("d-none");
        $("#txAmount").val("");
        $("#txNote").val("");
        $("#txMethod").val("");
        $("#txDate").val(new Date().toISOString().slice(0, 10));
        $("#txCategoryExpense").val("");
        $("#txCategoryIncome").val("");
        setType(1);
        getModal().show();
    }

    function openEdit(id) {
        const items = $("#txList").data("items") || [];
        const t = items.find(x => x.id === id);
        if (!t) return;
        $("#txId").val(t.id);
        $("#tmTxModalTitle").text("Edit Transaction");
        $("#txDelete").removeClass("d-none");
        $("#txAmount").val(t.amount);
        $("#txNote").val(t.note || "");
        $("#txMethod").val(t.paymentMethod || "");
        $("#txDate").val(t.date);
        setType(t.type);
        if (t.type === 1) $("#txCategoryExpense").val(t.categoryId || "");
        else $("#txCategoryIncome").val(t.categoryId || "");
        getModal().show();
    }

    $(function () {
        $("#txPrevMonth").on("click", function () { current.setMonth(current.getMonth() - 1); load(); });
        $("#txNextMonth").on("click", function () { current.setMonth(current.getMonth() + 1); load(); });
        $("#btnNewTx").on("click", openNew);
        $("#txTypeExpense").on("click", function () { setType(1); });
        $("#txTypeIncome").on("click", function () { setType(0); });
        $("#txSearch").on("input", function () { clearTimeout(searchTimer); searchTimer = setTimeout(load, 300); });

        $("#txTypeFilter").on("click", ".tm-pill", function () {
            $("#txTypeFilter .tm-pill").removeClass("active");
            $(this).addClass("active");
            typeFilter = $(this).data("type");
            load();
        });

        $(document).on("click", ".tx-open", function () { openEdit($(this).data("id")); });

        $("#txSave").on("click", function () {
            const amount = parseFloat($("#txAmount").val());
            if (!amount || amount <= 0) { TM.toast("Please enter a valid amount.", "warning"); return; }
            TM.post("/Transactions/Save", {
                Id: $("#txId").val(),
                Type: txType,
                Amount: amount,
                CategoryId: (txType === 1 ? $("#txCategoryExpense").val() : $("#txCategoryIncome").val()) || null,
                Date: $("#txDate").val(),
                Note: $("#txNote").val(),
                PaymentMethod: $("#txMethod").val()
            }).done(function () {
                getModal().hide();
                TM.toast("Transaction saved ✓");
                load();
            });
        });

        $("#txDelete").on("click", function () {
            TM.confirm("Delete this transaction?", function () {
                TM.post("/Transactions/Delete", { id: $("#txId").val() }).done(function () {
                    getModal().hide();
                    TM.toast("Transaction deleted");
                    load();
                });
            });
        });

        load();
    });
})();
