/* TADWEERK – scroll reveal, counters, nav active state, modals */
(function () {
  document.documentElement.classList.remove('no-js');
  document.documentElement.classList.add('js');
  var reduce = window.matchMedia && matchMedia('(prefers-reduced-motion: reduce)').matches;

  // Header shadow + scroll progress bar + active nav link
  var header = document.querySelector('.tw-nav');
  var bar = document.getElementById('scrollBar');
  function onScroll() {
    var y = window.scrollY, h = document.documentElement.scrollHeight - innerHeight;
    if (header) header.classList.toggle('scrolled', y > 10);
    if (bar) bar.style.width = (h > 0 ? (y / h) * 100 : 0) + '%';
  }
  window.addEventListener('scroll', onScroll, { passive: true });
  onScroll();

  var path = location.pathname.toLowerCase().replace(/\/index$/, '').replace(/\/$/, '') || '/';
  document.querySelectorAll('header nav a.nav-link').forEach(function (a) {
    var href = a.getAttribute('href') || '';
    var p = href.toLowerCase().replace(/\/index$/, '').replace(/\/$/, '') || '/';
    if (p === path) a.classList.add('active');
  });

  // Scroll reveal (.rv) + count-up ([data-n] and [data-count])
  var sel = 'main .card, main h2:not(.tw-h2):not(.ab-h2), main .table-responsive, main .alert';
  document.querySelectorAll(sel).forEach(function (el, i) {
    if (!el.classList.contains('rv') && !el.closest('.modal-backdrop')) {
      el.classList.add('rv');
      el.style.setProperty('--d', Math.min(i % 6, 5) * 0.07 + 's');
    }
  });

  function countEl(el) {
    var isN = el.hasAttribute('data-n');
    var n = parseFloat(isN ? el.dataset.n : el.dataset.count) || 0;
    var dec = isN ? (el.dataset.dec !== undefined ? +el.dataset.dec : 2) : parseInt(el.dataset.decimals || '0', 10);
    var suffix = el.dataset.suffix || '';
    if (reduce || n === 0) { el.textContent = n.toFixed(dec) + suffix; return; }
    var s = null;
    function f(ts) {
      s = s || ts;
      var p = Math.min((ts - s) / 1100, 1);
      var e = 1 - Math.pow(1 - p, 3);
      el.textContent = (n * e).toFixed(dec) + suffix;
      if (p < 1) requestAnimationFrame(f);
    }
    requestAnimationFrame(f);
  }

  if ('IntersectionObserver' in window) {
    var io = new IntersectionObserver(function (es) {
      es.forEach(function (e) {
        if (e.isIntersecting) {
          e.target.classList.add('in');
          e.target.querySelectorAll('[data-n], [data-count]').forEach(countEl);
          io.unobserve(e.target);
        }
      });
    }, { threshold: 0.12 });
    document.querySelectorAll('.rv').forEach(function (el) { io.observe(el); });

    var co = new IntersectionObserver(function (es) {
      es.forEach(function (e) {
        if (e.isIntersecting) { countEl(e.target); co.unobserve(e.target); }
      });
    }, { threshold: 0.35 });
    document.querySelectorAll('[data-count]').forEach(function (c) { co.observe(c); });
  } else {
    document.querySelectorAll('.rv').forEach(function (el) { el.classList.add('in'); });
    document.querySelectorAll('[data-n], [data-count]').forEach(countEl);
  }

  // Confetti for happy moments
  window.tadweerkConfetti = function () {
    if (reduce) return;
    var colors = ['#2E7D32', '#43a047', '#F5A524', '#FFD166', '#81c784', '#E8F5E9'];
    for (var i = 0; i < 70; i++) {
      var c = document.createElement('i');
      c.className = 'confetti';
      c.style.left = Math.random() * 100 + 'vw';
      c.style.background = colors[i % colors.length];
      c.style.setProperty('--dx', (Math.random() * 240 - 120) + 'px');
      c.style.animationDuration = (2 + Math.random() * 2.2) + 's';
      c.style.animationDelay = Math.random() * .5 + 's';
      c.style.borderRadius = i % 3 === 0 ? '50%' : '2px';
      document.body.appendChild(c);
      setTimeout(function (el) { el.remove(); }.bind(null, c), 5200);
    }
  };

  // Generic modal opener
  document.querySelectorAll('.modal-backdrop').forEach(function (m) {
    function close() { m.classList.remove('visible'); setTimeout(function () { m.remove(); }, 300); }
    m.querySelectorAll('[data-close]').forEach(function (b) { b.addEventListener('click', close); });
    m.addEventListener('click', function (e) { if (e.target === m) close(); });
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape' && document.body.contains(m)) close(); });
    if (m.hasAttribute('data-autoopen')) {
      setTimeout(function () {
        m.classList.add('visible');
        if (m.hasAttribute('data-confetti')) window.tadweerkConfetti();
      }, 350);
    }
  });
})();
