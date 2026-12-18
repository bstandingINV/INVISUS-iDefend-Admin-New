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
