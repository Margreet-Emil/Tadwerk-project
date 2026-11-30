/* TADWEERK – small motion helpers, no libraries */
(function () {
  var reduce = window.matchMedia && matchMedia('(prefers-reduced-motion: reduce)').matches;
  document.documentElement.classList.add('js');

  // header shadow + scroll progress bar + active nav link
  var header = document.getElementById('siteHeader');
  var bar = document.getElementById('scrollBar');
  function onScroll() {
    var y = window.scrollY, h = document.documentElement.scrollHeight - innerHeight;
    if (header) header.classList.toggle('scrolled', y > 10);
    if (bar) bar.style.width = (h > 0 ? (y / h) * 100 : 0) + '%';
  }
  window.addEventListener('scroll', onScroll, { passive: true }); onScroll();
  var path = location.pathname.toLowerCase().replace(/\/index$/, '').replace(/\/$/, '') || '/';
  document.querySelectorAll('header nav a').forEach(function (a) {
    var p = a.getAttribute('href').toLowerCase().replace(/\/index$/, '').replace(/\/$/, '') || '/';
    if (p === path) a.classList.add('active');
  });

  // scroll reveal: only blocks that start below the fold are hidden, so nothing flashes on load
  var targets = document.querySelectorAll('main .card, main .slide-up, main .section-title, main .flow, main .fact, main .mat, main .cycle-list .item, main .band, main .statband .s, main .quote, main .collage, main .cycle-svg');
  if (!reduce && 'IntersectionObserver' in window) {
    var io = new IntersectionObserver(function (entries) {
      entries.forEach(function (e) { if (e.isIntersecting) { var t = e.target; t.classList.add('in'); io.unobserve(t); setTimeout(function () { t.style.setProperty('--rd', '0s'); }, 1100); } });
    }, { threshold: .12, rootMargin: '0px 0px -40px 0px' });
    var seen = new Map();
    targets.forEach(function (el) {
      if (el.closest('.modal-backdrop')) return;
      if (el.getBoundingClientRect().top < innerHeight * .95) { el.classList.add('in'); return; }
      var parent = el.parentElement, n = (seen.get(parent) || 0); seen.set(parent, n + 1);
      el.style.setProperty('--rd', Math.min(n, 5) * 0.08 + 's');
      el.classList.add('reveal');
      if (el.classList.contains('cycle-list')) return;
      io.observe(el);
    });
    document.querySelectorAll('.flow').forEach(function (f) { f.classList.remove('reveal'); f.style.opacity = 1; f.style.transform = 'none'; io.observe(f); });
  } else { targets.forEach(function (el) { el.classList.add('in'); }); }

  // count-up numbers: <b data-count="123" data-decimals="1">
  function runCount(el) {
    var end = parseFloat(el.dataset.count || '0'), dec = parseInt(el.dataset.decimals || '0', 10), suffix = el.dataset.suffix || '';
    if (reduce || end === 0) { el.textContent = end.toFixed(dec) + suffix; return; }
    var t0 = null, dur = 1600;
    function step(t) {
      if (t0 === null) t0 = t;
      var p = Math.min((t - t0) / dur, 1), eased = 1 - Math.pow(1 - p, 3);
      el.textContent = (end * eased).toFixed(dec) + suffix;
      if (p < 1) requestAnimationFrame(step);
    }
    requestAnimationFrame(step);
  }
  var counters = document.querySelectorAll('[data-count]');
  if ('IntersectionObserver' in window) {
    var co = new IntersectionObserver(function (es) { es.forEach(function (e) { if (e.isIntersecting) { runCount(e.target); co.unobserve(e.target); } }); }, { threshold: .4 });
    counters.forEach(function (c) { co.observe(c); });
  } else counters.forEach(runCount);

  // rotating word in the hero
  var rot = document.querySelector('[data-rotate]');
  if (rot && !reduce) {
    var words = rot.dataset.rotate.split('|'), wi = 0, ci = words[0].length, del = true;
    rot.textContent = words[0];
    (function tick() {
      var w = words[wi];
      if (del) { ci--; rot.textContent = w.slice(0, ci); if (ci <= 0) { del = false; wi = (wi + 1) % words.length; } setTimeout(tick, 55); }
      else { var nw = words[wi]; ci++; rot.textContent = nw.slice(0, ci); if (ci >= nw.length) { del = true; setTimeout(tick, 1600); } else setTimeout(tick, 95); }
    })();
  }

  // button ripple
  document.addEventListener('click', function (e) {
    var b = e.target.closest('.btn'); if (!b || b.disabled || reduce) return;
    var r = b.getBoundingClientRect(), s = Math.max(r.width, r.height), sp = document.createElement('span');
    sp.className = 'ripple'; sp.style.width = sp.style.height = s + 'px';
    sp.style.left = (e.clientX - r.left - s / 2) + 'px'; sp.style.top = (e.clientY - r.top - s / 2) + 'px';
    b.appendChild(sp); setTimeout(function () { sp.remove(); }, 650);
  });

  // soft 3D tilt on product cards (mouse devices only)
  if (!reduce && matchMedia('(hover: hover)').matches) {
    document.querySelectorAll('.good').forEach(function (c) {
      c.addEventListener('mousemove', function (e) {
        var r = c.getBoundingClientRect(), x = (e.clientX - r.left) / r.width - .5, y = (e.clientY - r.top) / r.height - .5;
        c.style.transform = 'perspective(800px) rotateY(' + (x * 7) + 'deg) rotateX(' + (-y * 7) + 'deg) translateY(-5px)';
      });
      c.addEventListener('mouseleave', function () { c.style.transform = ''; });
    });
  }

  // confetti for happy moments: window.tadweerkConfetti()
  window.tadweerkConfetti = function () {
    if (reduce) return;
    var colors = ['#1F7A4D', '#4CB27F', '#F5A524', '#FFD166', '#7BC8A4', '#E8F5EE'];
    for (var i = 0; i < 70; i++) {
      var c = document.createElement('i'); c.className = 'confetti';
      c.style.left = Math.random() * 100 + 'vw'; c.style.background = colors[i % colors.length];
      c.style.setProperty('--dx', (Math.random() * 240 - 120) + 'px');
      c.style.animationDuration = (2 + Math.random() * 2.2) + 's'; c.style.animationDelay = Math.random() * .5 + 's';
      c.style.borderRadius = i % 3 === 0 ? '50%' : '2px';
      document.body.appendChild(c); setTimeout(function (el) { el.remove(); }.bind(null, c), 5200);
    }
  };

  // generic modal opener: <div class="modal-backdrop" data-autoopen> ... <button data-close>
  document.querySelectorAll('.modal-backdrop').forEach(function (m) {
    function close() { m.classList.remove('visible'); setTimeout(function () { m.remove(); }, 300); }
    m.querySelectorAll('[data-close]').forEach(function (b) { b.addEventListener('click', close); });
    m.addEventListener('click', function (e) { if (e.target === m) close(); });
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape' && document.body.contains(m)) close(); });
    if (m.hasAttribute('data-autoopen')) { setTimeout(function () { m.classList.add('visible'); if (m.hasAttribute('data-confetti')) window.tadweerkConfetti(); }, 350); }
  });
})();
