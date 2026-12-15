// Хелпер для стовпчикових діаграм Chart.js (+ підписи значень над стовпчиками)
(function () {
    const CAT_COLORS = {
        'чудовий': '#16c784', 'добрий': '#9bd13c', 'помірний': '#f5c518',
        'шкідливий': '#ff8a3d', 'дуже шкідливий': '#ef4444', 'дуже тяжкий': '#8e44ad',
        'небезпечний': '#6d1b3c',
        'excellent': '#16c784', 'good': '#9bd13c', 'moderate': '#f5c518',
        'unhealthy': '#ff8a3d', 'very unhealthy': '#ef4444', 'hazardous': '#8e44ad'
    };
    const FALLBACK = ['#16c784', '#9bd13c', '#f5c518', '#ff8a3d', '#ef4444', '#8e44ad'];
    const instances = {};

    window.renderBar = function (canvasId, cfg) {
        const el = document.getElementById(canvasId);
        if (!el || typeof Chart === 'undefined') return;

        if (window.ChartDataLabels && !window.__dlRegistered) {
            Chart.register(window.ChartDataLabels);
            window.__dlRegistered = true;
        }

        const datasets = cfg.series.map(function (s) {
            return {
                label: s.label,
                data: s.data,
                backgroundColor: cfg.colorByCategory
                    ? cfg.labels.map(function (l, i) { return CAT_COLORS[(l || '').toLowerCase()] || FALLBACK[i % FALLBACK.length]; })
                    : s.color,
                borderRadius: 8,
                maxBarThickness: 64
            };
        });

        instances[canvasId] = new Chart(el, {
            type: 'bar',
            data: { labels: cfg.labels, datasets: datasets },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                layout: { padding: { top: 18 } },
                plugins: {
                    title: { display: true, text: cfg.title, font: { size: 14, weight: '700' }, padding: { bottom: 14 } },
                    legend: { display: !cfg.colorByCategory },
                    datalabels: {
                        anchor: 'end', align: 'end', font: { weight: '700' },
                        formatter: function (v) { return v == null ? '' : v; }
                    }
                },
                scales: {
                    x: {
                        title: { display: !!cfg.xTitle, text: cfg.xTitle },
                        ticks: { maxRotation: 60, minRotation: 30 },
                        grid: { display: false }
                    },
                    y: { beginAtZero: true, grace: '10%' }
                }
            }
        });
    };

    // Збереження діаграми як PNG (для звіту до лабораторної)
    window.downloadChart = function (canvasId, fileName) {
        const el = document.getElementById(canvasId);
        if (!el) return;
        const a = document.createElement('a');
        a.href = el.toDataURL('image/png');
        a.download = (fileName || 'chart') + '.png';
        a.click();
    };
})();
