mergeInto(LibraryManager.library, {
  WGI_IsMobile: function () {
    var ua = navigator.userAgent || '';
    var iPadOs = navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1;
    return (/iPhone|iPad|iPod|Android/i.test(ua) || iPadOs) ? 1 : 0;
  },

  WGI_Init: function (targetPtr) {
    if (window.__wgi) { return; }

    var canvas = Module['canvas'] || document.querySelector('canvas');
    var state = { target: UTF8ToString(targetPtr), fields: {}, active: -1, canvas: canvas, startX: 0, startY: 0 };
    window.__wgi = state;

    var input = document.createElement('input');
    input.type = 'text';
    input.setAttribute('autocomplete', 'off');
    input.setAttribute('autocorrect', 'off');
    input.setAttribute('autocapitalize', 'off');
    input.setAttribute('spellcheck', 'false');
    input.style.cssText = 'position:fixed;left:0;top:0;width:10px;height:10px;opacity:0;border:0;margin:0;padding:0;background:transparent;color:transparent;font-size:16px;pointer-events:none;z-index:2147483647;';
    document.body.appendChild(input);
    state.input = input;

    function send(method, value) {
      Module['SendMessage'](state.target, method, value);
    }

    function hit(fx, fy) {
      var best = -1;
      var bestArea = 0;
      for (var key in state.fields) {
        var f = state.fields[key];
        var w = f.r - f.l;
        var h = f.b - f.t;
        if (w <= 0 || h <= 0) { continue; }
        if (fx >= f.l && fx <= f.r && fy >= f.t && fy <= f.b) {
          var area = w * h;
          if (best < 0 || area < bestArea) {
            best = parseInt(key, 10);
            bestArea = area;
          }
        }
      }
      return best;
    }

    function focusField(id) {
      var f = state.fields[id];
      if (!f) { return; }
      var r = canvas.getBoundingClientRect();
      input.type = f.password ? 'password' : (f.email ? 'email' : 'text');
      input.maxLength = f.maxLength > 0 ? f.maxLength : 524288;
      input.value = f.text || '';
      input.style.left = (r.left + f.l * r.width) + 'px';
      input.style.top = (r.top + f.t * r.height) + 'px';
      input.style.width = Math.max(10, (f.r - f.l) * r.width) + 'px';
      input.style.height = Math.max(10, (f.b - f.t) * r.height) + 'px';
      state.active = id;
      input.focus();
      try {
        var n = input.value.length;
        input.setSelectionRange(n, n);
      } catch (err) {}
    }

    canvas.addEventListener('touchstart', function (e) {
      var t = e.touches && e.touches[0];
      if (t) {
        state.startX = t.clientX;
        state.startY = t.clientY;
      }
    }, false);

    canvas.addEventListener('touchend', function (e) {
      var t = e.changedTouches && e.changedTouches[0];
      if (!t) { return; }
      if (Math.abs(t.clientX - state.startX) > 14 || Math.abs(t.clientY - state.startY) > 14) { return; }
      var r = canvas.getBoundingClientRect();
      if (r.width <= 0 || r.height <= 0) { return; }
      var id = hit((t.clientX - r.left) / r.width, (t.clientY - r.top) / r.height);
      if (id >= 0) {
        e.preventDefault();
        focusField(id);
      } else if (state.active >= 0) {
        input.blur();
      }
    }, false);

    input.addEventListener('input', function () {
      if (state.active < 0) { return; }
      var f = state.fields[state.active];
      if (f) { f.text = input.value; }
      send('OnWgiText', state.active + '|' + input.value);
    });

    input.addEventListener('keydown', function (e) {
      if (e.key === 'Enter' || e.keyCode === 13) {
        e.preventDefault();
        input.blur();
      }
    });

    input.addEventListener('blur', function () {
      var id = state.active;
      state.active = -1;
      if (id >= 0) { send('OnWgiBlur', String(id)); }
      window.scrollTo(0, 0);
    });
  },

  WGI_Register: function (id, password, email, maxLength) {
    var s = window.__wgi;
    if (!s) { return; }
    s.fields[id] = { password: password !== 0, email: email !== 0, maxLength: maxLength, l: 0, t: 0, r: 0, b: 0, text: '' };
  },

  WGI_Update: function (id, l, t, r, b, textPtr) {
    var s = window.__wgi;
    if (!s) { return; }
    var f = s.fields[id];
    if (!f) { return; }
    var text = UTF8ToString(textPtr);
    f.l = l;
    f.t = t;
    f.r = r;
    f.b = b;
    f.text = text;
    if (s.active === id && s.input.value !== text) { s.input.value = text; }
  },

  WGI_Unregister: function (id) {
    var s = window.__wgi;
    if (!s) { return; }
    delete s.fields[id];
    if (s.active === id) { s.input.blur(); }
  }
});
