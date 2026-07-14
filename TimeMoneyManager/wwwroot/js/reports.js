/* Reports & Insights: yearly money report, month breakdown, task analysis */
(function () {
    "use strict";

    let year = new Date().getFullYear();
    let taskDays = 30;
    let chMonthly, chBreakdown, chPerDay, chPriority, chWeekday;

    const monthNames = ["January", "February", "March", "April", "May", "June",
        "July", "August", "September", "October", "November", "December"];
    const prioNames = ["Low", "Medium", "High", "Urgent"];
    const prioColors = ["#94a3b8", "#3b82f6", "#f97316", "#ef4444"];

    function destroy(c) { if (c) c.destroy(); return null; }

    /* ---------- money ---------- */
    function loadMoney() {
        $("#rpYearLabel").text(year);
        $("#btnYearCsv").attr("href", "/Reports/DownloadYearlyCsv?year=" + year);

        $.get("/Reports/MonthlyMoney", { year: year }).done(function (res) {
            $("#rpTotIncome").text(TM.fmtMoney(res.totalIncome));
            $("#rpTotExpense").text(TM.fmtMoney(res.totalExpense));
            $("#rpTotSaved").text(TM.fmtMoney(res.totalSaved));

            $("#rpMonthTable").html(res.months.map(function (m) {
                const has = m.income || m.expense;
                return "<tr" + (has ? "" : ' class="opacity-50"') + ">" +
                    '<td class="fw-bold">' + m.label + "</td>" +
                    '<td class="text-end tm-amount-in">' + TM.fmtMoney(m.income) + "</td>" +
                    '<td class="text-end tm-amount-out">' + TM.fmtMoney(m.expense) + "</td>" +
                    '<td class="text-end fw-bold' + (m.balance < 0 ? " text-danger" : "") + '">' + TM.fmtMoney(m.balance) + "</td>" +
                    '<td class="text-end"><a class="btn btn-sm btn-light" title="Download month CSV" href="/Reports/DownloadTransactionsCsv?year=' + year + "&month=" + m.month + '"><i class="bi bi-download"></i></a></td>' +
                    "</tr>";
            }).join(""));

            chMonthly = destroy(chMonthly);
            chMonthly = new Chart(document.getElementById("chartMonthly"), {
                type: "bar",
                data: {
                    labels: res.months.map(m => m.label),
                    datasets: [
                        { label: "Income", data: res.months.map(m => m.income), backgroundColor: "#10b981", borderRadius: 6, maxBarThickness: 22 },
                        { label: "Expense", data: res.months.map(m => m.expense), backgroundColor: "#f43f5e", borderRadius: 6, maxBarThickness: 22 }
                    ]
                },
                options: {
                    plugins: {
                        legend: { position: "bottom", labels: { boxWidth: 10, usePointStyle: true, font: { size: 11, weight: 600 } } },
                        tooltip: { callbacks: { label: ctx => " " + ctx.dataset.label + ": " + TM.fmtMoney(ctx.raw) } }
                    },
                    scales: {
                        y: { grid: { color: "#eef2f7" }, ticks: { font: { size: 10 } } },
                        x: { grid: { display: false }, ticks: { font: { size: 10, weight: 600 } } }
                    }
                }
            });
        });
    }

    function loadBreakdown() {
        const month = parseInt($("#rpMonthPick").val(), 10);
        $.get("/Reports/MonthBreakdown", { year: year, month: month }).done(function (res) {
            chBreakdown = destroy(chBreakdown);
            if (!res.byCategory.length) {
                $("#rpBreakdownList").html('<div class="tm-empty"><i class="bi bi-cash-coin"></i>No expenses in ' + monthNames[month - 1] + " " + year + ".</div>");
                return;
            }
            chBreakdown = new Chart(document.getElementById("chartBreakdown"), {
                type: "doughnut",
                data: {
                    labels: res.byCategory.map(c => c.name),
                    datasets: [{ data: res.byCategory.map(c => c.total), backgroundColor: res.byCategory.map(c => c.color), borderWidth: 2, borderColor: "#fff" }]
                },
                options: {
                    cutout: "62%",
                    plugins: {
                        legend: { display: false },
                        tooltip: { callbacks: { label: ctx => " " + ctx.label + ": " + TM.fmtMoney(ctx.raw) } }
                    }
                }
            });
            $("#rpBreakdownList").html(res.byCategory.map(function (c) {
                return '<div class="d-flex align-items-center gap-2 mb-2">' +
                    '<div class="tm-disc" style="background:' + c.color + ';width:32px;height:32px;flex:0 0 32px;font-size:.85rem"><i class="bi ' + c.icon + '"></i></div>' +
                    '<div class="flex-grow-1">' +
                    '  <div class="d-flex justify-content-between"><span class="fw-bold small">' + TM.esc(c.name) + '</span><span class="fw-bolder small">' + TM.fmtMoney(c.total) + " · " + c.percent + "%</span></div>" +
                    '  <div class="tm-progress" style="height:7px"><div style="width:' + c.percent + "%;background:" + c.color + '"></div></div>' +
                    "</div></div>";
            }).join("") + '<div class="text-end fw-bolder mt-2">Total: ' + TM.fmtMoney(res.total) + "</div>");
        });
    }

    /* ---------- tasks ---------- */
    function loadTasks() {
        $("#btnTaskCsv").attr("href", "/Reports/DownloadTaskCsv?days=" + taskDays);
        $.get("/Reports/TaskAnalysis", { days: taskDays }).done(function (res) {
            $("#taTotal").text(res.total);
            $("#taRate").text(res.completionRate + "%");
            $("#taCompleted").text(res.completed);
            $("#taOverdue").text(res.overdue);
            $("#taBusiest").text(res.busiestDay);
            $("#taRoutine").text(res.fromRoutines);

            const step = res.days > 40 ? Math.ceil(res.days / 30) : 1;
            chPerDay = destroy(chPerDay);
            chPerDay = new Chart(document.getElementById("chartPerDay"), {
                type: "line",
                data: {
                    labels: res.perDay.map(d => d.label),
                    datasets: [
                        { label: "Completed", data: res.perDay.map(d => d.completed), borderColor: "#10b981", backgroundColor: "rgba(16,185,129,.15)", fill: true, tension: .35, pointRadius: res.days > 40 ? 0 : 3 },
                        { label: "Planned", data: res.perDay.map(d => d.total), borderColor: "#a5b4fc", borderDash: [5, 4], fill: false, tension: .35, pointRadius: 0 }
                    ]
                },
                options: {
                    plugins: { legend: { position: "bottom", labels: { boxWidth: 10, usePointStyle: true, font: { size: 11, weight: 600 } } } },
                    scales: {
                        y: { beginAtZero: true, grid: { color: "#eef2f7" }, ticks: { precision: 0, font: { size: 10 } } },
                        x: { grid: { display: false }, ticks: { font: { size: 9 }, autoSkip: true, maxTicksLimit: 15 } }
                    }
                }
            });

            if (!res.byCategory.length) {
                $("#taByCategory").html('<div class="tm-empty"><i class="bi bi-tags"></i>No tasks in this range.</div>');
            } else {
                $("#taByCategory").html(res.byCategory.map(function (c) {
                    const pct = c.total > 0 ? Math.round(c.completed / c.total * 100) : 0;
                    return '<div class="mb-3">' +
                        '<div class="d-flex justify-content-between mb-1"><span class="fw-bold small">' + TM.esc(c.name) + '</span><span class="small text-muted">' + c.completed + "/" + c.total + " done · " + pct + "%</span></div>" +
                        '<div class="tm-progress"><div style="width:' + pct + "%;background:" + c.color + '"></div></div>' +
                        "</div>";
                }).join(""));
            }

            chPriority = destroy(chPriority);
            chPriority = new Chart(document.getElementById("chartPriority"), {
                type: "bar",
                data: {
                    labels: prioNames,
                    datasets: [
                        { label: "Completed", data: res.byPriority.map(p => p.completed), backgroundColor: prioColors, borderRadius: 6, maxBarThickness: 30 },
                        { label: "Not done", data: res.byPriority.map(p => p.total - p.completed), backgroundColor: "#e2e8f0", borderRadius: 6, maxBarThickness: 30 }
                    ]
                },
                options: {
                    plugins: { legend: { position: "bottom", labels: { boxWidth: 10, usePointStyle: true, font: { size: 11, weight: 600 } } }, title: { display: true, text: "Priority (stacked)", font: { size: 12, weight: 700 } } },
                    scales: {
                        x: { stacked: true, grid: { display: false }, ticks: { font: { size: 11, weight: 600 } } },
                        y: { stacked: true, beginAtZero: true, grid: { color: "#eef2f7" }, ticks: { precision: 0 } }
                    }
                }
            });

            chWeekday = destroy(chWeekday);
            chWeekday = new Chart(document.getElementById("chartWeekday"), {
                type: "bar",
                data: {
                    labels: res.byWeekday.map(d => d.day),
                    datasets: [{ label: "Tasks", data: res.byWeekday.map(d => d.total), backgroundColor: "#6366f1", borderRadius: 6, maxBarThickness: 30 }]
                },
                options: {
                    plugins: { legend: { display: false }, title: { display: true, text: "Tasks per weekday", font: { size: 12, weight: 700 } } },
                    scales: {
                        x: { grid: { display: false }, ticks: { font: { size: 11, weight: 600 } } },
                        y: { beginAtZero: true, grid: { color: "#eef2f7" }, ticks: { precision: 0 } }
                    }
                }
            });
        });
    }

    $(function () {
        // month picker options
        const now = new Date();
        $("#rpMonthPick").html(monthNames.map((n, i) => '<option value="' + (i + 1) + '"' + (i === now.getMonth() ? " selected" : "") + ">" + n + "</option>").join(""));

        $("#rpPrevYear").on("click", function () { year--; loadMoney(); loadBreakdown(); });
        $("#rpNextYear").on("click", function () { year++; loadMoney(); loadBreakdown(); });
        $("#rpMonthPick").on("change", loadBreakdown);

        $("#taRange").on("click", ".tm-pill", function () {
            $("#taRange .tm-pill").removeClass("active");
            $(this).addClass("active");
            taskDays = $(this).data("days");
            loadTasks();
        });

        loadMoney();
        loadBreakdown();
        loadTasks();
    });
})();
