(function () {
  var dlg = document.getElementById('edit-info');
  if (!dlg) return;

  var countrySel = dlg.querySelector('[name="Edit.Country"]');
  var stateSel = dlg.querySelector('[name="Edit.State"]');
  var loaded = false;

  function fill(sel, items, current) {
    sel.innerHTML = '';
    items.forEach(function (name) {
      var o = document.createElement('option');
      o.value = name;
      o.textContent = name;
      if (name === current) o.selected = true;
      sel.appendChild(o);
    });
  }

  function load(country, currentState) {
    var url = '?handler=Reference&country=' + encodeURIComponent(country || '');
    return fetch(url, { credentials: 'same-origin', headers: { 'Accept': 'application/json' } })
      .then(function (r) { if (!r.ok) throw new Error('reference'); return r.json(); })
      .then(function (d) {
        if (!loaded) { fill(countrySel, d.countries, country); loaded = true; }
        if (d.states.length === 0) {
          fill(stateSel, ['n/a'], 'n/a');
          stateSel.disabled = true;
        } else {
          stateSel.disabled = false;
          fill(stateSel, d.states, currentState);
        }
      })
      .catch(function () { /* keep the current values; the server checks them on save */ });
  }

  function open() {
    if (!dlg.open) dlg.showModal();
    if (!loaded) load(dlg.dataset.country, dlg.dataset.state);
  }

  Array.prototype.forEach.call(document.querySelectorAll('[data-open="edit-info"]'), function (b) {
    b.addEventListener('click', open);
  });
  Array.prototype.forEach.call(dlg.querySelectorAll('[data-close]'), function (b) {
    b.addEventListener('click', function () { dlg.close(); });
  });
  dlg.addEventListener('click', function (e) { if (e.target === dlg) dlg.close(); });
  countrySel.addEventListener('change', function () { load(countrySel.value, ''); });

  if (dlg.dataset.openOnLoad === 'true') open();
})();

(function () {
  var dlg = document.getElementById('cancel-account');
  if (!dlg) return;
  var sel = dlg.querySelector('select[name="cancelReasonId"]');
  var loaded = false;

  function open() {
    if (!dlg.open) dlg.showModal();
    if (loaded) return;
    fetch('?handler=CancelReasons', { credentials: 'same-origin', headers: { 'Accept': 'application/json' } })
      .then(function (r) { if (!r.ok) throw new Error('reasons'); return r.json(); })
      .then(function (items) {
        items.forEach(function (i) {
          var o = document.createElement('option');
          o.value = i.id;
          o.textContent = i.name;
          sel.appendChild(o);
        });
        loaded = true;
      })
      .catch(function () { /* the list stays empty; the form cannot be submitted without a reason */ });
  }

  Array.prototype.forEach.call(document.querySelectorAll('[data-open="cancel-account"]'), function (b) {
    b.addEventListener('click', open);
  });
  Array.prototype.forEach.call(dlg.querySelectorAll('[data-close]'), function (b) {
    b.addEventListener('click', function () { dlg.close(); });
  });
  dlg.addEventListener('click', function (e) { if (e.target === dlg) dlg.close(); });
})();

(function () {
  var dlg = document.getElementById('adv-search');
  if (!dlg) return;
  Array.prototype.forEach.call(document.querySelectorAll('[data-open="adv-search"]'), function (b) {
    b.addEventListener('click', function () {
      if (dlg.open) return;
      var f = dlg.querySelector('form');
      if (f) f.reset();               // always open blank: no values left over from an earlier search
      dlg.showModal();
    });
  });
  Array.prototype.forEach.call(dlg.querySelectorAll('[data-close]'), function (b) {
    b.addEventListener('click', function () { dlg.close(); });
  });
  dlg.addEventListener('click', function (e) { if (e.target === dlg) dlg.close(); });
  var clear = dlg.querySelector('[data-clear]');
  if (clear) clear.addEventListener('click', function () {
    Array.prototype.forEach.call(dlg.querySelectorAll('input'), function (i) { i.value = ''; });
    Array.prototype.forEach.call(dlg.querySelectorAll('select'), function (s) { s.selectedIndex = 0; });
  });
})();

(function () {
  var dlg = document.getElementById('update-payment');
  if (!dlg) return;
  var form = dlg.querySelector('form');
  Array.prototype.forEach.call(document.querySelectorAll('[data-open="update-payment"]'), function (b) {
    b.addEventListener('click', function () { if (!dlg.open) dlg.showModal(); });
  });
  Array.prototype.forEach.call(dlg.querySelectorAll('[data-close]'), function (b) {
    b.addEventListener('click', function () { dlg.close(); });
  });
  dlg.addEventListener('click', function (e) { if (e.target === dlg) dlg.close(); });
  // Never leave card details sitting in a closed dialog.
  dlg.addEventListener('close', function () { form.reset(); });
  form.addEventListener('submit', function () {
    setTimeout(function () { form.reset(); }, 0);
  });
})();

(function () {
  var dlg = document.getElementById('sub-details');
  if (!dlg) return;
  Array.prototype.forEach.call(document.querySelectorAll('[data-open="sub-details"]'), function (b) {
    b.addEventListener('click', function () { if (!dlg.open) dlg.showModal(); });
  });
  Array.prototype.forEach.call(dlg.querySelectorAll('[data-close]'), function (b) {
    b.addEventListener('click', function () { dlg.close(); });
  });
  dlg.addEventListener('click', function (e) { if (e.target === dlg) dlg.close(); });
})();

(function () {
  var dlg = document.getElementById('alerts-all');
  if (!dlg) return;
  var items = dlg.querySelectorAll('.alert-item');
  var empty = document.getElementById('alerts-empty');
  var chips = dlg.querySelectorAll('[data-filter]');
  function apply(f) {
    var shown = 0;
    Array.prototype.forEach.call(items, function (el) {
      var show = f === 'all' || el.getAttribute('data-status') === f;
      el.hidden = !show;
      if (show) shown++;
    });
    if (empty) empty.hidden = shown !== 0;
    Array.prototype.forEach.call(chips, function (c) { c.classList.toggle('chip-on', c.getAttribute('data-filter') === f); });
  }
  Array.prototype.forEach.call(chips, function (c) {
    c.addEventListener('click', function () { apply(c.getAttribute('data-filter')); });
  });
  Array.prototype.forEach.call(document.querySelectorAll('[data-open="alerts-all"]'), function (b) {
    b.addEventListener('click', function () { apply('active'); if (!dlg.open) dlg.showModal(); });
  });
  Array.prototype.forEach.call(dlg.querySelectorAll('[data-close]'), function (b) {
    b.addEventListener('click', function () { dlg.close(); });
  });
  dlg.addEventListener('click', function (e) { if (e.target === dlg) dlg.close(); });
  if (dlg.getAttribute('data-open-on-load') === 'true') { apply('active'); dlg.showModal(); }
})();

(function () {
  // Activity / Billing / Notes tabs: switch panels without reloading the page.
  var tabs = document.querySelectorAll('#feed [data-panel]');
  var bodies = document.querySelectorAll('#feed [data-panel-body]');
  Array.prototype.forEach.call(tabs, function (t) {
    t.addEventListener('click', function () {
      var name = t.getAttribute('data-panel');
      Array.prototype.forEach.call(tabs, function (x) { x.classList.toggle('on', x === t); });
      Array.prototype.forEach.call(bodies, function (b) {
        if (b.getAttribute('data-panel-body') === name) b.removeAttribute('hidden');
        else b.setAttribute('hidden', 'hidden');
      });
    });
  });

  // Add note dialog
  var dlg = document.getElementById('add-note');
  if (!dlg) return;
  Array.prototype.forEach.call(document.querySelectorAll('[data-open="add-note"]'), function (b) {
    b.addEventListener('click', function () {
      if (dlg.open) return;
      dlg.showModal();
      var ta = dlg.querySelector('textarea');
      if (ta) ta.focus();
    });
  });
  Array.prototype.forEach.call(dlg.querySelectorAll('[data-close]'), function (b) {
    b.addEventListener('click', function () { dlg.close(); });
  });
  dlg.addEventListener('click', function (e) { if (e.target === dlg) dlg.close(); });
})();
