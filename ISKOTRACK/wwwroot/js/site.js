
(function () {
  'use strict';


  document.addEventListener('submit', function (e) {
    var msg = e.target.getAttribute && e.target.getAttribute('data-confirm');
    if (msg && !window.confirm(msg)) e.preventDefault();
  });

 
  document.querySelectorAll('[data-filter-input]').forEach(function (input) {
    var target = document.querySelector(input.getAttribute('data-filter-input'));
    if (!target) return;
    var emptySel = input.getAttribute('data-filter-empty');
    var empty = emptySel ? document.querySelector(emptySel) : null;
    var items = target.querySelectorAll('[data-search]');

    var scope = input.closest('.filters') || document;
    var pills = scope.querySelectorAll('[data-pill]');
    var pill = 'all';

    function apply() {
      var q = input.value.trim().toLowerCase();
      var shown = 0;
      items.forEach(function (item) {
        var match = q === '' || (item.getAttribute('data-search') || '').indexOf(q) >= 0;
        if (match && pill !== 'all') {
          match = item.getAttribute('data-' + pill) === 'yes';
        }
        item.hidden = !match;
        if (match) shown++;
      });
      if (empty) empty.hidden = shown > 0;
    }

    pills.forEach(function (button) {
      button.addEventListener('click', function () {
        pill = button.getAttribute('data-pill');
        pills.forEach(function (other) {
          var on = other === button;
          other.classList.toggle('active', on);
          other.setAttribute('aria-pressed', on ? 'true' : 'false');
        });
        apply();
      });
    });

    input.addEventListener('input', apply);

   
    var wanted = new URLSearchParams(window.location.search).get('show');
    if (wanted) {
      pills.forEach(function (button) {
        if (button.getAttribute('data-pill') === wanted && !button.disabled) button.click();
      });
    }
    apply();
  });

  
  document.querySelectorAll('input[type=password]').forEach(function (input) {
    if (input.closest('.pw-wrap')) return;

    var wrap = document.createElement('div');
    wrap.className = 'pw-wrap';
    input.parentNode.insertBefore(wrap, input);
    wrap.appendChild(input);

    var btn = document.createElement('button');
    btn.type = 'button';
    btn.className = 'pw-toggle';
    btn.setAttribute('aria-label', 'Show password');
    btn.setAttribute('aria-pressed', 'false');
    btn.textContent = 'Show';
    wrap.appendChild(btn);

    function setShown(show) {
      input.type = show ? 'text' : 'password';
      btn.setAttribute('aria-pressed', show ? 'true' : 'false');
      btn.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
      btn.textContent = show ? 'Hide' : 'Show';
    }

    btn.addEventListener('click', function () {
      setShown(input.type === 'password');
      input.focus();
    });

    
    if (input.form) input.form.addEventListener('submit', function () { setShown(false); });
  });


  var spyLinks = Array.prototype.slice.call(document.querySelectorAll('.public-head nav a[data-spy]'));
  var spySections = spyLinks
    .map(function (link) { return { link: link, el: document.getElementById(link.getAttribute('data-spy')) }; })
    .filter(function (item) { return item.el; });

  if (spySections.length > 0) {
    var ticking = false;

    var updateSpy = function () {
      ticking = false;
      var line = window.scrollY + 140; 
      var atBottom = window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 4;
      var current = spySections[0];

      spySections.forEach(function (item) {
        if (item.el.getBoundingClientRect().top + window.scrollY <= line) current = item;
      });
      if (atBottom) current = spySections[spySections.length - 1];

      spySections.forEach(function (item) {
        var on = item === current;
        item.link.classList.toggle('active', on);
        if (on) item.link.setAttribute('aria-current', 'location');
        else item.link.removeAttribute('aria-current');
      });
    };

    window.addEventListener('scroll', function () {
      if (!ticking) { ticking = true; window.requestAnimationFrame(updateSpy); }
    }, { passive: true });
    window.addEventListener('resize', updateSpy);
    updateSpy();
  }


  document.querySelectorAll('input[data-uppercase]').forEach(function (input) {
    input.addEventListener('input', function () {
      var start = input.selectionStart;
      var end = input.selectionEnd;
      var upper = input.value.toUpperCase();
      if (upper !== input.value) {
        input.value = upper;
        try { input.setSelectionRange(start, end); } catch (err) { /* not supported for this type */ }
      }
    });
    input.addEventListener('blur', function () { input.value = input.value.trim(); });
  });

  // A limit shared by several boxes, e.g. first + middle + last name must fit in 100 characters:
 
  document.querySelectorAll('[data-limit-group]').forEach(function (group) {
    var name = group.getAttribute('data-limit-group');
    var max = parseInt(group.getAttribute('data-limit-max'), 10);
    var inputs = group.querySelectorAll('input[type=text], input:not([type])');
    var form = group.closest('form');
    var error = form ? form.querySelector('[data-limit-error="' + name + '"]') : null;
    if (!max || !error || inputs.length === 0) return;

    function total() {
      var parts = [];
      inputs.forEach(function (input) {
        var value = input.value.trim();
        if (value) parts.push(value);
      });
      return parts.join(' ').length;
    }

    function check() {
      var over = total() > max;
      error.textContent = over ? 'Full name must be ' + max + ' characters or fewer in total.' : '';
      inputs.forEach(function (input) { input.classList.toggle('input-validation-error', over); });
      return !over;
    }

    inputs.forEach(function (input) { input.addEventListener('input', check); });
    if (form) form.addEventListener('submit', function (e) {
      if (!check()) {
        e.preventDefault();
        inputs[inputs.length - 1].focus();
      }
    });
  });

  
  document.querySelectorAll('[data-required-when]').forEach(function (field) {
    var trigger = document.querySelector(field.getAttribute('data-required-when'));
    if (!trigger) return;
    var value = field.getAttribute('data-required-value');
    var message = field.getAttribute('data-required-message') || 'This field is required.';
    var label = field.closest('label');
    var hint = label ? label.querySelector('[data-required-hint]') : null;
    var error = label ? label.querySelector('.field-error') : null;

    function needed() { return trigger.value === value; }

    function clear() {
      if (error) error.textContent = '';
      field.classList.remove('input-validation-error');
    }

    function sync() {
      var on = needed();
      field.setAttribute('aria-required', on ? 'true' : 'false');
      if (hint) hint.textContent = on ? '(required when rejecting)' : '(optional)';
      if (!on) clear();
    }

    function check() {
      if (needed() && field.value.trim() === '') {
        if (error) error.textContent = message;
        field.classList.add('input-validation-error');
        return false;
      }
      clear();
      return true;
    }

    trigger.addEventListener('change', sync);
    field.addEventListener('input', function () { if (field.value.trim() !== '') clear(); });
    if (field.form) field.form.addEventListener('submit', function (e) {
      if (!check()) {
        e.preventDefault();
        field.focus();
      }
    });
    sync();
  });

  document.querySelectorAll('input[type=file][data-upload]').forEach(function (input) {
    var types = (input.getAttribute('data-types') || '').split(',').filter(Boolean);
    var max = Number(input.getAttribute('data-max') || 0);
    var maxText = input.getAttribute('data-max-text') || '';
    var typesText = input.getAttribute('data-types-text') || types.join(', ').toUpperCase();
    var needed = input.getAttribute('data-required') === 'true';
    var label = input.closest('label');
    var error = label ? label.querySelector('.field-error') : null;

    function check() {
      var file = input.files && input.files[0];
      var message = '';
      if (!file) {
        if (needed) message = input.getAttribute('data-required-message') || 'Attach this file.';
      } else {
        var dot = file.name.lastIndexOf('.');
        var ext = dot >= 0 ? file.name.substring(dot + 1).toLowerCase() : '';
        if (ext === 'jpeg') ext = 'jpg';
        if (types.indexOf(ext) < 0) message = 'Only ' + typesText + ' files are accepted.';
        else if (file.size === 0) message = 'The file is empty.';
        else if (max && file.size > max) message = 'The file must be ' + maxText + ' or smaller.';
      }
      if (error) error.textContent = message;
      input.classList.toggle('input-validation-error', !!message);
      return !message;
    }

    input.addEventListener('change', check);
    if (input.form) input.form.addEventListener('submit', function (e) {
      if (!check()) {
        if (!e.defaultPrevented) input.focus();
        e.preventDefault();
      }
    });
  });

  document.querySelectorAll('[data-after]').forEach(function (later) {
    var earlier = document.querySelector(later.getAttribute('data-after'));
    if (!earlier) return;
    var label = later.closest('label');
    var error = label ? label.querySelector('[data-after-error]') : null;
    var message = later.getAttribute('data-after-message') || 'This date must be later.';

    function ok() {
      if (!earlier.value || !later.value) return true;
      return later.value > earlier.value;   
    }

    function show() {
      var good = ok();
      if (error) error.textContent = good ? '' : message;
      later.classList.toggle('input-validation-error', !good);
      return good;
    }

    earlier.addEventListener('change', show);
    later.addEventListener('change', show);
    if (later.form) later.form.addEventListener('submit', function (e) {
      if (!show()) { e.preventDefault(); later.focus(); }
    });
  });

  document.querySelectorAll('[data-criterion-form]').forEach(function (form) {
    var field = form.querySelector('[data-criterion-field]');
    var operator = form.querySelector('[data-criterion-operator]');
    var box = form.querySelector('[data-criterion-input]');
    var hint = form.querySelector('[data-criterion-hint]');
    var error = form.querySelector('[data-criterion-error]');
    var selects = {};
    form.querySelectorAll('[data-criterion-select]').forEach(function (s) { selects[s.getAttribute('data-criterion-select')] = s; });
    if (!field || !operator || !box) return;

    var hints = {
      Gwa: 'GWA runs from 1.00 (best) to 5.00. "2.50 or better" is written as <= 2.50.',
      College: 'The student\'s college must match exactly.',
      YearLevel: 'Year level from 1 to 5.',
      IncomeBracket: 'The student\'s income bracket must match exactly.'
    };

    function active() { return selects[field.value] || null; }

    function sync() {
      var list = active();
      Object.keys(selects).forEach(function (key) {
        selects[key].hidden = selects[key] !== list;
      });
      if (list) {
        // The visible list shows the value; the text box stays hidden and is what gets posted.
        list.value = box.value;
        box.hidden = true;
      } else {
        box.hidden = false;
        box.inputMode = field.value === 'Gwa' ? 'decimal' : 'text';
        box.placeholder = field.value === 'Gwa' ? 'e.g. 2.50' : '';
      }
      var fixed = field.value === 'College' || field.value === 'IncomeBracket';
      if (fixed) operator.value = '=';
      Array.prototype.forEach.call(operator.options, function (o) { o.disabled = fixed && o.value !== '=' && o.value !== ''; });
      if (hint) hint.textContent = hints[field.value] || 'Choose a field first.';
      if (error) error.textContent = '';
    }

    function validate() {
      var v = box.value.trim();
      var msg = '';
      if (!field.value) msg = 'Choose what to compare.';
      else if (!v) msg = 'Enter the value to compare with.';
      else if (field.value === 'Gwa') {
        var n = Number(v);
        if (isNaN(n) || n < 1 || n > 5) msg = 'GWA must be between 1.00 and 5.00.';
      } else if (field.value === 'YearLevel') {
        var y = Number(v);
        if (!/^\d+$/.test(v) || y < 1 || y > 5) msg = 'Year level must be between 1 and 5.';
      }
      if (error) error.textContent = msg;
      box.classList.toggle('input-validation-error', !!msg);
      return !msg;
    }

    Object.keys(selects).forEach(function (key) {
      selects[key].addEventListener('change', function () { box.value = selects[key].value; if (error) error.textContent = ''; });
    });
    field.addEventListener('change', function () { box.value = ''; sync(); });
    box.addEventListener('input', function () { if (error) error.textContent = ''; });
    form.addEventListener('submit', function (e) {
      if (!validate()) { e.preventDefault(); (active() || box).focus(); }
    });
    sync();
  });

  // An empty "Deadline" is bound as 0001-01-01. Clear it so the date picker starts empty.
  document.querySelectorAll('input[type=date]').forEach(function (d) {
    if (d.value && d.value.indexOf('0001') === 0) d.value = '';
  });
})();
