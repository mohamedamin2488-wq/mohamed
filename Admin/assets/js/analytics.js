document.addEventListener("DOMContentLoaded", () => {
  const d = window.analyticsData;
  if (!d || typeof Chart === "undefined") return;

  const rtl = document.documentElement.dir === "rtl";
  const money = (v) => d.currency + Number(v).toLocaleString(undefined, { maximumFractionDigits: 2 });
  const grid = "#3a3d52", tick = "#a0a4b8";
  const palette = ["#FF6B35", "#3498DB", "#2ECC71", "#9B59B6", "#F39C12", "#1ABC9C", "#E74C3C", "#95A5A6"];
  Chart.defaults.font.family = rtl ? "Cairo, Inter, sans-serif" : "Inter, sans-serif";
  const tooltip = { backgroundColor: "#242837", titleColor: "#fff", bodyColor: "#a0a4b8", borderColor: grid, borderWidth: 1, padding: 12, rtl };
  const axes = (moneyY) => ({
    x: { reverse: rtl, grid: { display: false }, ticks: { color: tick, maxRotation: 0, autoSkip: true, maxTicksLimit: 12 } },
    y: { position: rtl ? "right" : "left", beginAtZero: true, grid: { color: grid }, border: { display: false },
         ticks: { color: tick, callback: (v) => (moneyY ? money(v) : v), precision: 0 } },
  });
  const legend = { position: "bottom", rtl, labels: { color: tick, usePointStyle: true, pointStyle: "circle", padding: 14 } };
  const el = (id) => document.getElementById(id);

  // Revenue (line) + orders (bars)
  if (el("aDaily")) {
    new Chart(el("aDaily"), {
      data: {
        labels: d.daily.labels,
        datasets: [
          { type: "line", label: d.labels.revenue, data: d.daily.revenue, borderColor: "#FF6B35", backgroundColor: "rgba(255,107,53,.15)",
            fill: true, tension: .35, borderWidth: 3, pointRadius: 2, yAxisID: "y" },
          { type: "bar", label: d.labels.orders, data: d.daily.orders, backgroundColor: "rgba(52,152,219,.45)", borderRadius: 4, yAxisID: "y1" },
        ],
      },
      options: {
        responsive: true, maintainAspectRatio: false, interaction: { intersect: false, mode: "index" },
        plugins: { legend, tooltip: { ...tooltip, callbacks: { label: (c) => c.dataset.yAxisID === "y" ? `${c.dataset.label}: ${money(c.parsed.y)}` : `${c.dataset.label}: ${c.parsed.y}` } } },
        scales: {
          ...axes(true),
          y1: { position: rtl ? "left" : "right", beginAtZero: true, grid: { display: false }, ticks: { color: tick, precision: 0 } },
        },
      },
    });
  }

  const doughnut = (id, series) => {
    if (!el(id)) return;
    const empty = !series.values.length;
    new Chart(el(id), {
      type: "doughnut",
      data: {
        labels: empty ? ["—"] : series.labels,
        datasets: [{ data: empty ? [1] : series.values, backgroundColor: empty ? ["#3a3d52"] : palette, borderWidth: 0, hoverOffset: 8 }],
      },
      options: {
        responsive: true, maintainAspectRatio: false, cutout: "65%",
        plugins: { legend: { ...legend, position: "right" }, tooltip: { ...tooltip, callbacks: { label: (c) => empty ? "" : `${c.label}: ${money(c.parsed)}` } } },
      },
    });
  };
  doughnut("aCategory", d.category);
  doughnut("aPayment", d.payment);

  const bars = (id, series, color, isMoney) => {
    if (!el(id)) return;
    new Chart(el(id), {
      type: "bar",
      data: { labels: series.labels, datasets: [{ data: series.values, backgroundColor: color, borderRadius: 6 }] },
      options: {
        responsive: true, maintainAspectRatio: false,
        plugins: { legend: { display: false }, tooltip: { ...tooltip, callbacks: { label: (c) => (isMoney ? money(c.parsed.y) : c.parsed.y) } } },
        scales: axes(isMoney),
      },
    });
  };
  bars("aHour", d.hour, "rgba(155,89,182,.7)", false);
  bars("aWeekday", d.weekday, "rgba(46,204,113,.7)", true);
});
