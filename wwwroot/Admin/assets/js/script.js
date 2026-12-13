document.addEventListener("DOMContentLoaded", () => {
  // ---------------- Sidebar ----------------
  const sidebar = document.getElementById("sidebar");
  const menuToggle = document.getElementById("menuToggle");
  const menuToggleMobile = document.getElementById("MenuToggleMobile");

  if (sidebar && localStorage.getItem("sidebarCollapsed") === "1" && window.innerWidth > 991) {
    sidebar.classList.add("collapsed");
  }

  menuToggle?.addEventListener("click", (e) => {
    e.stopPropagation();
    sidebar.classList.toggle("collapsed");
    localStorage.setItem("sidebarCollapsed", sidebar.classList.contains("collapsed") ? "1" : "0");
  });

  menuToggleMobile?.addEventListener("click", (e) => {
    e.stopPropagation();
    sidebar.classList.toggle("mobile-open");
  });

  document.addEventListener("click", (e) => {
    if (sidebar?.classList.contains("mobile-open") && !sidebar.contains(e.target) && !menuToggleMobile?.contains(e.target)) {
      sidebar.classList.remove("mobile-open");
    }
  });

  // ---------------- Toasts ----------------
  document.querySelectorAll(".admin-toast").forEach((el) => {
    const toast = bootstrap.Toast.getOrCreateInstance(el, { delay: Number(el.dataset.bsDelay) || 4000 });
    toast.show();
  });

  // ---------------- Confirm dialogs ----------------
  // Any <form data-confirm="message"> asks before submitting.
  const modalEl = document.getElementById("confirmModal");
  let pendingForm = null;
  if (modalEl) {
    const modal = new bootstrap.Modal(modalEl);
    document.addEventListener("submit", (e) => {
      const form = e.target;
      if (!(form instanceof HTMLFormElement) || !form.dataset.confirm || form.dataset.confirmed === "1") return;
      e.preventDefault();
      pendingForm = form;
      document.getElementById("confirmModalText").textContent = form.dataset.confirm;
      modal.show();
    });
    document.getElementById("confirmModalOk").addEventListener("click", () => {
      if (!pendingForm) return;
      pendingForm.dataset.confirmed = "1";
      modal.hide();
      pendingForm.requestSubmit ? pendingForm.requestSubmit() : pendingForm.submit();
    });
  }

  // Auto-submit filters (selects / date inputs with data-autosubmit)
  document.querySelectorAll("[data-autosubmit]").forEach((el) =>
    el.addEventListener("change", () => el.form?.submit())
  );

  // ---------------- Image preview ----------------
  document.querySelectorAll("[data-image-input]").forEach((input) => {
    const preview = document.querySelector(input.dataset.imageInput);
    input.addEventListener("change", () => {
      const file = input.files?.[0];
      if (!file || !preview) return;
      const reader = new FileReader();
      reader.onload = (ev) => {
        preview.style.backgroundImage = `url('${ev.target.result}')`;
        preview.classList.add("has-image");
      };
      reader.readAsDataURL(file);
    });
    preview?.addEventListener("click", () => input.click());
  });

  // ---------------- Charts ----------------
  const data = window.dashboardData;
  if (!data || typeof Chart === "undefined") return;

  const money = (v) => data.currency + Number(v).toLocaleString(undefined, { maximumFractionDigits: 2 });
  const gridColor = "#3a3d52";
  const tickColor = "#a0a4b8";

  const revenueEl = document.getElementById("revenueChart");
  if (revenueEl) {
    const ctx = revenueEl.getContext("2d");
    const gradient = ctx.createLinearGradient(0, 0, 0, 320);
    gradient.addColorStop(0, "rgba(255, 107, 53, 0.35)");
    gradient.addColorStop(1, "rgba(255, 107, 53, 0)");

    const revenueChart = new Chart(ctx, {
      type: "line",
      data: {
        labels: data.revenue.week.labels,
        datasets: [{
          label: data.revenueLabel || "Revenue",
          data: data.revenue.week.values,
          borderColor: "#FF6B35",
          backgroundColor: gradient,
          borderWidth: 3,
          fill: true,
          tension: 0.4,
          pointRadius: 4,
          pointHoverRadius: 7,
          pointBackgroundColor: "#FF6B35",
          pointBorderColor: "#fff",
          pointBorderWidth: 2,
        }],
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        interaction: { intersect: false, mode: "index" },
        plugins: {
          legend: { display: false },
          tooltip: {
            backgroundColor: "#242837", titleColor: "#fff", bodyColor: "#a0a4b8",
            borderColor: gridColor, borderWidth: 1, padding: 12, displayColors: false,
            callbacks: { label: (c) => money(c.parsed.y) },
          },
        },
        scales: {
          y: { beginAtZero: true, grid: { color: gridColor }, border: { display: false }, ticks: { color: tickColor, callback: (v) => money(v) } },
          x: { grid: { display: false }, ticks: { color: tickColor, maxRotation: 0, autoSkip: true, maxTicksLimit: 12 } },
        },
      },
    });

    document.querySelectorAll("#revenueFilters .filter-btn").forEach((btn) => {
      btn.addEventListener("click", () => {
        document.querySelectorAll("#revenueFilters .filter-btn").forEach((b) => b.classList.remove("active"));
        btn.classList.add("active");
        const series = data.revenue[btn.dataset.range];
        revenueChart.data.labels = series.labels;
        revenueChart.data.datasets[0].data = series.values;
        revenueChart.update();
      });
    });
  }

  const statusEl = document.getElementById("orderStatusChart");
  if (statusEl) {
    const colors = {
      Pending: "#F39C12", Confirmed: "#3498DB", Preparing: "#9B59B6",
      Delivering: "#1ABC9C", Delivered: "#2ECC71", Cancelled: "#E74C3C",
    };
    const total = data.status.values.reduce((a, b) => a + Number(b), 0);
    new Chart(statusEl.getContext("2d"), {
      type: "doughnut",
      data: {
        labels: data.status.labels,
        datasets: [{
          data: total ? data.status.values : data.status.values.map(() => 0),
          backgroundColor: (data.status.keys || data.status.labels).map((l) => colors[l] || "#888"),
          borderWidth: 0,
          hoverOffset: 10,
        }],
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        cutout: "68%",
        plugins: {
          legend: {
            position: "bottom",
            labels: { color: tickColor, padding: 14, font: { size: 12 }, usePointStyle: true, pointStyle: "circle" },
          },
          tooltip: {
            backgroundColor: "#242837", titleColor: "#fff", bodyColor: "#a0a4b8",
            borderColor: gridColor, borderWidth: 1, padding: 12,
          },
        },
      },
    });
  }
});
