/* VisioNAT Official Site — Zero-dependency interactive UI & real-time LUT comparator */
(function () {
  "use strict";

  // 1. Respect prefers-reduced-motion on hero autoplaying video
  var mq = window.matchMedia("(prefers-reduced-motion: reduce)");
  function syncReducedMotion(prefers) {
    document.querySelectorAll("video[autoplay]").forEach(function (v) {
      if (prefers) {
        v.removeAttribute("autoplay");
        v.pause();
      }
    });
  }
  syncReducedMotion(mq.matches);
  if (typeof mq.addEventListener === "function") {
    mq.addEventListener("change", function (e) { syncReducedMotion(e.matches); });
  }

  // 2. Mobile navigation menu
  var menuBtn = document.getElementById("mobile-menu-btn");
  var navLinks = document.getElementById("nav-links");
  if (menuBtn && navLinks) {
    menuBtn.addEventListener("click", function () {
      var open = navLinks.classList.toggle("is-open");
      menuBtn.setAttribute("aria-expanded", String(open));
    });
    navLinks.addEventListener("click", function (e) {
      if (e.target.tagName === "A") {
        navLinks.classList.remove("is-open");
        menuBtn.setAttribute("aria-expanded", "false");
      }
    });
  }

  // 3. Language switcher
  var langSelect = document.getElementById("lang-select");
  if (langSelect) {
    langSelect.addEventListener("change", function () {
      if (langSelect.value) {
        window.location.href = langSelect.value;
      }
    });
  }

  // 4. Accessible tab groups (Gallery & Usage Guide)
  document.querySelectorAll("[data-tabs]").forEach(function (group) {
    var btns = Array.prototype.slice.call(group.querySelectorAll('[role="tab"]'));
    var panels = btns.map(function (b) { return document.getElementById(b.getAttribute("aria-controls")); });
    function activate(targetBtn) {
      btns.forEach(function (b, i) {
        var active = b === targetBtn;
        b.setAttribute("aria-selected", String(active));
        b.tabIndex = active ? 0 : -1;
        if (panels[i]) panels[i].hidden = !active;
      });
    }
    btns.forEach(function (b, idx) {
      b.addEventListener("click", function () { activate(b); });
      b.addEventListener("keydown", function (e) {
        if (e.key === "ArrowRight" || e.key === "ArrowLeft") {
          e.preventDefault();
          var dir = e.key === "ArrowRight" ? 1 : -1;
          var next = btns[(idx + dir + btns.length) % btns.length];
          next.focus();
          activate(next);
        }
      });
    });
  });

  // 5. Fallback light-dismiss for browsers without <dialog closedby="any">
  if (typeof HTMLDialogElement !== "undefined" && !("closedBy" in HTMLDialogElement.prototype)) {
    document.querySelectorAll('dialog[closedby="any"]').forEach(function (dialog) {
      dialog.addEventListener("click", function (event) {
        if (event.target !== dialog) return;
        var rect = dialog.getBoundingClientRect();
        var inside = (
          rect.top <= event.clientY &&
          event.clientY <= rect.top + rect.height &&
          rect.left <= event.clientX &&
          event.clientX <= rect.left + rect.width
        );
        if (!inside) dialog.close();
      });
    });
  }

  // 6. Toast helper
  var toast = document.getElementById("nat-toast");
  var toastTimer = null;
  function showToast(msg) {
    if (!toast) return;
    toast.textContent = msg;
    toast.hidden = false;
    clearTimeout(toastTimer);
    toastTimer = setTimeout(function () { toast.hidden = true; }, 1900);
  }

  // 7. Media Lightbox & Full Demo Video Dialog (video mounted on demand, preload="none")
  var mediaDialog = document.getElementById("media-dialog");
  var mediaTitle = document.getElementById("media-dialog-title");
  var mediaBody = document.getElementById("media-dialog-body");

  function clearMedia() {
    if (!mediaBody) return;
    var vid = mediaBody.querySelector("video");
    if (vid) {
      vid.pause();
      vid.removeAttribute("src");
      vid.load();
    }
    mediaBody.textContent = "";
  }

  if (mediaDialog) {
    mediaDialog.addEventListener("close", function () {
      clearMedia();
      mediaDialog.returnValue = "";
    });
  }

  document.querySelectorAll("[data-lightbox]").forEach(function (el) {
    el.addEventListener("click", function () {
      if (!mediaDialog || !mediaBody || !mediaTitle) return;
      clearMedia();
      mediaTitle.textContent = el.getAttribute("data-title") || "Preview";
      var img = document.createElement("img");
      img.className = "lightbox-img";
      img.src = el.getAttribute("data-lightbox");
      img.alt = el.getAttribute("data-title") || "VisioNAT preview";
      mediaBody.appendChild(img);
      mediaDialog.showModal();
    });
  });

  document.querySelectorAll("[data-video-src]").forEach(function (el) {
    el.addEventListener("click", function () {
      if (!mediaDialog || !mediaBody || !mediaTitle) return;
      clearMedia();
      mediaTitle.textContent = el.getAttribute("data-title") || "VisioNAT Demo";
      var vid = document.createElement("video");
      vid.className = "modal-video";
      vid.controls = true;
      vid.preload = "none";
      vid.playsInline = true;
      var poster = el.getAttribute("data-video-poster");
      if (poster) vid.poster = poster;
      vid.src = el.getAttribute("data-video-src");
      mediaBody.appendChild(vid);
      mediaDialog.showModal();
      vid.play().catch(function () {});
    });
  });

  // 8. Support QR Dialog
  var supportDialog = document.getElementById("support-dialog");
  document.querySelectorAll("[data-open-support]").forEach(function (btn) {
    btn.addEventListener("click", function () {
      if (supportDialog) supportDialog.showModal();
    });
  });
  if (supportDialog) {
    supportDialog.addEventListener("close", function () {
      supportDialog.returnValue = "";
    });
  }

  // 9. Copy buttons
  var copiedText = document.body.getAttribute("data-copied-text") || "Copied";
  document.querySelectorAll("[data-copy]").forEach(function (btn) {
    btn.addEventListener("click", function () {
      var val = btn.getAttribute("data-copy") || "";
      if (navigator.clipboard && navigator.clipboard.writeText) {
        navigator.clipboard.writeText(val).then(function () {
          showToast(copiedText);
        }).catch(function () {
          showToast(val.slice(0, 32));
        });
      } else {
        var ta = document.createElement("textarea");
        ta.value = val;
        document.body.appendChild(ta);
        ta.select();
        try { document.execCommand("copy"); showToast(copiedText); } catch (_e) {}
        ta.remove();
      }
    });
  });

  // 10. Real-time VisioNAT Before/After LUT Comparator
  var stage = document.getElementById("compare-stage");
  var rawImg = document.getElementById("compare-raw-img");
  var cmpCanvas = document.getElementById("compare-canvas");
  var graphCanvas = document.getElementById("lut-graph-canvas");
  var splitRange = document.getElementById("compare-split");
  var inGamma = document.getElementById("lut-gamma");
  var inDark = document.getElementById("lut-dark");
  var inKelvin = document.getElementById("lut-kelvin");
  var inScurve = document.getElementById("lut-scurve");
  var outGamma = document.getElementById("out-gamma");
  var outDark = document.getElementById("out-dark");
  var outKelvin = document.getElementById("out-kelvin");
  var afterBadge = document.getElementById("compare-after-badge");
  var graphMode = document.getElementById("lut-graph-mode");
  var presetBtns = Array.prototype.slice.call(document.querySelectorAll("[data-lut-preset]"));

  var PRESETS = {
    shadow: { gamma: 1.68, dark: 55, kelvin: 6500, scurve: true },
    tactical: { gamma: 1.48, dark: 38, kelvin: 6500, scurve: true },
    night: { gamma: 1.24, dark: 22, kelvin: 5000, scurve: false },
    standard: { gamma: 1.00, dark: 0, kelvin: 6500, scurve: false }
  };

  if (stage && rawImg && cmpCanvas && inGamma && inDark && inKelvin && inScurve) {
    var cw = 960;
    var ch = 540;
    cmpCanvas.width = cw;
    cmpCanvas.height = ch;
    var cctx = cmpCanvas.getContext("2d", { willReadFrequently: true });
    var srcPixels = null;
    var dstImage = null;

    var lutR = new Uint8Array(256);
    var lutG = new Uint8Array(256);
    var lutB = new Uint8Array(256);

    function computeLuts(gamma, darkPct, kelvin, scurve) {
      var dark = darkPct / 100.0;
      var t = Math.max(0, (6500 - kelvin) / 2500.0);
      var mR = 1.0 + 0.06 * t;
      var mG = 1.0 - 0.04 * t;
      var mB = 1.0 - 0.24 * t;
      var invG = 1.0 / Math.max(0.5, gamma);
      for (var i = 0; i < 256; i++) {
        var x = i / 255.0;
        var y = Math.pow(x, invG);
        if (dark > 0) {
          y += dark * 0.24 * Math.pow(1.0 - x, 2.15) * (1.0 - Math.exp(-x * 16.0));
        }
        if (scurve) {
          var s = y * y * (3.0 - 2.0 * y);
          y = y * 0.60 + s * 0.40;
        }
        var r = Math.max(0, Math.min(255, Math.round(y * mR * 255)));
        var g = Math.max(0, Math.min(255, Math.round(y * mG * 255)));
        var b = Math.max(0, Math.min(255, Math.round(y * mB * 255)));
        lutR[i] = r;
        lutG[i] = g;
        lutB[i] = b;
      }
    }

    function drawLutGraph(scurve) {
      if (!graphCanvas) return;
      var gctx = graphCanvas.getContext("2d");
      var gw = graphCanvas.width;
      var gh = graphCanvas.height;
      gctx.clearRect(0, 0, gw, gh);
      gctx.fillStyle = "#050a14";
      gctx.fillRect(0, 0, gw, gh);

      // Subtle grid
      gctx.strokeStyle = "rgba(132, 152, 186, 0.16)";
      gctx.lineWidth = 1;
      for (var k = 1; k < 4; k++) {
        var gx = (gw / 4) * k;
        var gy = (gh / 4) * k;
        gctx.beginPath(); gctx.moveTo(gx, 0); gctx.lineTo(gx, gh); gctx.stroke();
        gctx.beginPath(); gctx.moveTo(0, gy); gctx.lineTo(gw, gy); gctx.stroke();
      }

      // Linear reference line
      gctx.strokeStyle = "rgba(132, 152, 186, 0.34)";
      gctx.setLineDash([4, 4]);
      gctx.beginPath(); gctx.moveTo(0, gh); gctx.lineTo(gw, 0); gctx.stroke();
      gctx.setLineDash([]);

      // Soft cyan fill under RGB average curve
      gctx.beginPath();
      gctx.moveTo(0, gh);
      for (var i = 0; i < 256; i++) {
        var avg = (lutR[i] + lutG[i] + lutB[i]) / 3.0;
        var px = (i / 255.0) * gw;
        var py = gh - (avg / 255.0) * (gh - 6) - 3;
        gctx.lineTo(px, py);
      }
      gctx.lineTo(gw, gh);
      gctx.closePath();
      var grad = gctx.createLinearGradient(0, 0, 0, gh);
      grad.addColorStop(0, "rgba(0, 229, 231, 0.32)");
      grad.addColorStop(1, "rgba(0, 229, 231, 0.02)");
      gctx.fillStyle = grad;
      gctx.fill();

      // RGB channels if warm Night Shield is active, otherwise crisp cyan curve
      var drawCurve = function (lut, color, width) {
        gctx.strokeStyle = color;
        gctx.lineWidth = width;
        gctx.beginPath();
        for (var j = 0; j < 256; j++) {
          var cx = (j / 255.0) * gw;
          var cy = gh - (lut[j] / 255.0) * (gh - 6) - 3;
          if (j === 0) gctx.moveTo(cx, cy); else gctx.lineTo(cx, cy);
        }
        gctx.stroke();
      };
      if (parseInt(inKelvin.value, 10) < 6400) {
        drawCurve(lutR, "rgba(255, 130, 110, 0.72)", 1.6);
        drawCurve(lutB, "rgba(96, 165, 255, 0.72)", 1.6);
      }
      drawCurve(lutG, "#00e5e7", 2.4);

      if (graphMode) {
        graphMode.textContent = scurve ? "S-Curve" : "Linear";
      }
    }

    function applyLut() {
      var gamma = parseFloat(inGamma.value);
      var dark = parseInt(inDark.value, 10);
      var kelvin = parseInt(inKelvin.value, 10);
      var scurve = !!inScurve.checked;
      if (outGamma) outGamma.textContent = gamma.toFixed(2);
      if (outDark) outDark.textContent = dark + "%";
      if (outKelvin) outKelvin.textContent = kelvin + "K";
      if (afterBadge) {
        var compactBadge = window.innerWidth <= 420;
        if (compactBadge) {
          afterBadge.textContent = "γ " + gamma.toFixed(2) + (scurve ? " · S" : (kelvin < 6400 ? " · " + kelvin + "K" : ""));
        } else {
          var parts = ["VisioNAT", "γ " + gamma.toFixed(2)];
          if (scurve) parts.push("S-Curve");
          else if (kelvin < 6400) parts.push(kelvin + "K");
          afterBadge.textContent = parts.join(" · ");
        }
      }
      computeLuts(gamma, dark, kelvin, scurve);
      drawLutGraph(scurve);
      if (!srcPixels || !dstImage) return;
      var dst = dstImage.data;
      for (var i = 0; i < srcPixels.length; i += 4) {
        dst[i] = lutR[srcPixels[i]];
        dst[i + 1] = lutG[srcPixels[i + 1]];
        dst[i + 2] = lutB[srcPixels[i + 2]];
        dst[i + 3] = 255;
      }
      cctx.putImageData(dstImage, 0, 0);
    }

    function captureSource() {
      try {
        cctx.drawImage(rawImg, 0, 0, cw, ch);
        var id = cctx.getImageData(0, 0, cw, ch);
        srcPixels = new Uint8ClampedArray(id.data);
        dstImage = id;
        applyLut();
      } catch (_err) {
        drawLutGraph(!!inScurve.checked);
      }
    }

    if (rawImg.complete && rawImg.naturalWidth > 0) {
      captureSource();
    } else {
      rawImg.addEventListener("load", captureSource, { once: true });
    }

    if (splitRange) {
      var syncSplit = function () {
        stage.style.setProperty("--split", splitRange.value + "%");
      };
      splitRange.addEventListener("input", syncSplit);
      syncSplit();
    }

    function clearActivePresets() {
      presetBtns.forEach(function (b) { b.classList.remove("is-active"); });
    }

    [inGamma, inDark, inKelvin].forEach(function (el) {
      el.addEventListener("input", function () {
        clearActivePresets();
        applyLut();
      });
    });
    inScurve.addEventListener("change", function () {
      clearActivePresets();
      applyLut();
    });
    window.addEventListener("resize", function () {
      applyLut();
    });

    presetBtns.forEach(function (btn) {
      btn.addEventListener("click", function () {
        var key = btn.getAttribute("data-lut-preset");
        var p = PRESETS[key];
        if (!p) return;
        clearActivePresets();
        btn.classList.add("is-active");
        inGamma.value = String(p.gamma);
        inDark.value = String(p.dark);
        inKelvin.value = String(p.kelvin);
        inScurve.checked = p.scurve;
        applyLut();
      });
    });

    var copyPresetBtn = document.getElementById("copy-preset-code");
    if (copyPresetBtn) {
      copyPresetBtn.addEventListener("click", function () {
        var gamma = parseFloat(inGamma.value).toFixed(2);
        var dark = parseInt(inDark.value, 10);
        var kelvin = Math.max(4500, Math.min(6500, parseInt(inKelvin.value, 10)));
        var scurve = inScurve.checked ? 1 : 0;
        var code = "GCC:P:WebPreset:" + gamma + ":50:50:" + scurve;
        if (dark > 0 || kelvin < 6500) {
          code += ":" + dark + ":40:" + kelvin + ":0:0";
        }
        var okMsg = copyPresetBtn.getAttribute("data-copied-preset") || copiedText;
        if (navigator.clipboard && navigator.clipboard.writeText) {
          navigator.clipboard.writeText(code).then(function () {
            showToast(okMsg);
          }).catch(function () {
            showToast(code);
          });
        } else {
          var ta = document.createElement("textarea");
          ta.value = code;
          document.body.appendChild(ta);
          ta.select();
          try { document.execCommand("copy"); showToast(okMsg); } catch (_e) {}
          ta.remove();
        }
      });
    }
  }
})();
