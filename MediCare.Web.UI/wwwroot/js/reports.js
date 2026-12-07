// Chart.js helpers for the report screens (Task 13).
// Colours: one fixed order, never repeated, so a series keeps its colour on every chart.
(function () {
    var palette = {
        blue: '#257de0',     // appointments / revenue
        aqua: '#00b894',     // collected
        orange: '#f47230',   // refunded
        violet: '#6a4ce2',
        grid: '#e6e6e6',
        text: '#666666'
    };

    function baseOptions(horizontal, money) {
        var valueAxis = {
            beginAtZero: true,
            grid: { color: palette.grid },
            border: { display: false },
            ticks: {
                color: palette.text,
                precision: money ? undefined : 0,
                callback: function (v) { return Number(v).toLocaleString(); }
            }
        };
        var labelAxis = {
            grid: { display: false },
            ticks: { color: palette.text, autoSkip: true, maxRotation: 0 }
        };

        return {
            responsive: true,
            maintainAspectRatio: false,
            indexAxis: horizontal ? 'y' : 'x',
            interaction: { mode: 'index', intersect: false },
            plugins: {
                legend: { display: false, labels: { boxWidth: 12, color: palette.text } },
                tooltip: {
                    callbacks: {
                        label: function (ctx) {
                            var v = horizontal ? ctx.parsed.x : ctx.parsed.y;
                            var text = money ? Number(v).toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 }) : Number(v).toLocaleString();
                            return (ctx.dataset.label ? ctx.dataset.label + ': ' : '') + text;
                        }
                    }
                }
            },
            scales: horizontal ? { x: valueAxis, y: labelAxis } : { x: labelAxis, y: valueAxis }
        };
    }

    function make(id, type, labels, datasets, opts) {
        var el = document.getElementById(id);
        if (!el || typeof Chart === 'undefined') return null;
        opts = opts || {};
        var options = baseOptions(!!opts.horizontal, !!opts.money);
        if (datasets.length > 1) options.plugins.legend.display = true;
        return new Chart(el, { type: type, data: { labels: labels, datasets: datasets }, options: options });
    }

    function bars(label, data, color) {
        return { label: label, data: data, backgroundColor: color, borderRadius: 4, borderSkipped: 'start', maxBarThickness: 28 };
    }

    window.mcCharts = {
        palette: palette,
        bar: function (id, labels, label, data, color, opts) {
            return make(id, 'bar', labels, [bars(label, data, color || palette.blue)], opts);
        },
        groupedBar: function (id, labels, series, opts) {
            return make(id, 'bar', labels, series.map(function (s) { return bars(s.label, s.data, s.color); }), opts);
        },
        line: function (id, labels, series, opts) {
            return make(id, 'line', labels, series.map(function (s) {
                return {
                    label: s.label, data: s.data, borderColor: s.color, backgroundColor: s.color,
                    borderWidth: 2, pointRadius: labels.length > 31 ? 0 : 3, pointHoverRadius: 5, tension: 0
                };
            }), opts);
        }
    };
})();
