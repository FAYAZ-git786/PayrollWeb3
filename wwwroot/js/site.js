(function () {
  var root = document.documentElement;

  function applyTheme(t) {
    root.setAttribute('data-bs-theme', t);
    try { localStorage.setItem('theme', t); } catch (e) {}
    var ic = document.getElementById('themeIcon');
    if (ic) ic.className = t === 'dark' ? 'bi bi-sun' : 'bi bi-moon-stars';
    if (window.Chart) {
      Chart.defaults.color = t === 'dark' ? '#cbd5e1' : '#475569';
      Chart.defaults.borderColor = t === 'dark' ? '#334155' : '#e2e8f0';
      Object.values(Chart.instances).forEach(function (c) { c.update(); });
    }
  }

  document.addEventListener('DOMContentLoaded', function () {
    // dark mode toggle
    var cur = root.getAttribute('data-bs-theme') || 'light';
    var ic = document.getElementById('themeIcon');
    if (ic) ic.className = cur === 'dark' ? 'bi bi-sun' : 'bi bi-moon-stars';
    var tg = document.getElementById('themeToggle');
    if (tg) tg.addEventListener('click', function () {
      applyTheme(root.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark');
    });

    // toast notifications
    document.querySelectorAll('.toast').forEach(function (t) {
      new bootstrap.Toast(t, { delay: 4500 }).show();
    });

    // animated number counters
    document.querySelectorAll('[data-count]').forEach(function (el) {
      var target = parseFloat(el.dataset.count) || 0, pre = el.dataset.prefix || '', start = null, dur = 900;
      function step(ts) {
        if (!start) start = ts;
        var p = Math.min((ts - start) / dur, 1);
        el.textContent = pre + Math.round(target * (1 - Math.pow(1 - p, 3))).toLocaleString('en-US');
        if (p < 1) requestAnimationFrame(step);
      }
      requestAnimationFrame(step);
    });
  });
})();
