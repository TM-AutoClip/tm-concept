// The app's file (TM Concept): Three.js helpers and tested templates (window.TM3); not changed by the model.
// Every frame is drawn from the time alone (renderFrame(t)): the render seeks frames out of order, in several browsers at once.
(function () {
  "use strict";
  var THREE = window.THREE;
  var input = window.INPUT || {};
  var style = input.style || {};
  var colors = style.colors || {};
  var theme = input.theme || {};
  var width = input.width || 1080;
  var height = input.height || 1920;
  var duration = Math.max(0.04, input.durationSeconds || 1);
  var scenes = input.scenes || [];
  var root = document.getElementById("root");
  var aspect = width / height;
  var unit = Math.min(width, height);
  var FOV = 50;
  var DISTANCE = 5;
  var shared = null;
  var textures = {};

  function css(name) {
    if (colors[name]) return colors[name];
    if (name === "background") return theme.background || "#000000";
    if (name === "accent" || name === "accent2") return theme.accent || "#FFFFFF";
    if (name === "surface") return theme.background || "#000000";
    return theme.text || "#FFFFFF";
  }

  function color(name) {
    return new THREE.Color(css(name));
  }

  function clamp(x, low, high) {
    return Math.min(high, Math.max(low, x));
  }

  function ease(x) {
    var v = clamp(x, 0, 1);
    return v * v * (3 - 2 * v);
  }

  // mulberry32: the same seed gives the same numbers in every browser and every frame.
  function random(seed) {
    var a = (Number(seed) >>> 0) || 1;
    return function () {
      a = (a + 0x6D2B79F5) | 0;
      var t = Math.imul(a ^ (a >>> 15), 1 | a);
      t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
      return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
    };
  }

  // The one renderer: its canvas is the frame (preserveDrawingBuffer so the capture reads what was drawn), under the page's titles.
  function renderer() {
    if (shared) return shared;
    shared = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true, alpha: false, powerPreference: "low-power" });
    shared.setPixelRatio(1);
    shared.setSize(width, height, false);
    shared.outputColorSpace = THREE.SRGBColorSpace;
    shared.setClearColor(color("background"), 1);
    var canvas = shared.domElement;
    canvas.style.cssText = "position:absolute;left:0;top:0;width:100%;height:100%;display:block";
    root.insertBefore(canvas, root.firstChild);
    return shared;
  }

  function camera(fov) {
    var c = new THREE.PerspectiveCamera(fov || FOV, aspect, 0.1, 200);
    c.position.set(0, 0, DISTANCE);
    return c;
  }

  // The size of the frame on a plane at that distance from a camera with that field of view.
  function view(fov, distance) {
    var tall = 2 * Math.tan(THREE.MathUtils.degToRad((fov || FOV) / 2)) * (distance || DISTANCE);
    return { width: tall * aspect, height: tall };
  }

  // Crops the picture to the frame's shape, like CSS object-fit: cover.
  function cover(texture) {
    var picture = texture.image;
    if (!picture || !picture.width || !picture.height) return;
    var ratio = picture.width / picture.height;
    if (ratio > aspect) {
      texture.repeat.set(aspect / ratio, 1);
      texture.offset.set((1 - aspect / ratio) / 2, 0);
    } else {
      texture.repeat.set(1, ratio / aspect);
      texture.offset.set(0, (1 - ratio / aspect) / 2);
    }
    texture.needsUpdate = true;
  }

  // Every image load, so no frame is drawn before its pictures: the render waits for them (HyperFrames "buildReady"; three.js r187's
  // loading manager keeps its counts private, so the render's own three.js adapter cannot see them).
  var pending = [];

  function ready() {
    return Promise.all(pending);
  }

  // A scene image (a file name in the video's folder) as a texture; the render waits until it is loaded (a missing file does not stop it).
  function texture(name) {
    if (!name) return null;
    if (textures[name]) return textures[name];
    var done;
    pending.push(new Promise(function (resolve) { done = resolve; }));
    var loaded = new THREE.TextureLoader().load(String(name), function (t) { cover(t); done(); }, undefined, function () { done(); });
    loaded.colorSpace = THREE.SRGBColorSpace;
    textures[name] = loaded;
    window.__hf = window.__hf || {};
    window.__hf.buildReady = window.__hf.buildReady || {};
    window.__hf.buildReady.tm3 = ready();
    return loaded;
  }

  // A plane that shows the image full frame in front of TM3.camera at its start, a quarter larger for camera moves.
  function imagePlane(name, options) {
    var o = options || {};
    var size = view(o.fov, o.distance);
    var margin = o.margin || 1.25;
    var material = new THREE.MeshBasicMaterial({ map: texture(name), transparent: true, toneMapped: false });
    var mesh = new THREE.Mesh(new THREE.PlaneGeometry(size.width * margin, size.height * margin), material);
    mesh.position.z = o.z || 0;
    return mesh;
  }

  function sceneAt(t) {
    var index = 0;
    for (var i = 0; i < scenes.length; i++) {
      if (scenes[i].startSeconds <= t) index = i;
    }
    var scene = scenes[index] || { startSeconds: 0, durationSeconds: duration };
    var progress = scene.durationSeconds > 0 ? clamp((t - scene.startSeconds) / scene.durationSeconds, 0, 1) : 0;
    return { scene: scene, index: index, progress: progress };
  }

  // A title over the 3D picture: the template's title (window.TM) when the video has a template, a plain one otherwise.
  function title(text) {
    var el;
    if (window.TM && window.TM.title) {
      el = window.TM.title(String(text));
    } else {
      el = document.createElement("div");
      el.textContent = String(text);
      el.style.cssText = "position:absolute;left:8%;right:8%;top:12%;text-align:center;font-weight:700;line-height:1.15";
      el.style.color = css("text");
      el.style.fontSize = Math.round(unit * 0.07) + "px";
    }
    root.appendChild(el);
    return el;
  }

  // Seeded particles: positions from the seed, motion from the time (no state between frames).
  var PARTICLES = {
    dust: { count: 600, size: 0.02, fall: 0.05, drift: 0.12, color: "text", opacity: 0.45 },
    snow: { count: 900, size: 0.035, fall: 0.35, drift: 0.15, color: "text", opacity: 0.8 },
    rain: { count: 1200, size: 0.015, fall: 2.6, drift: 0.02, color: "text", opacity: 0.5 },
    sparks: { count: 400, size: 0.04, fall: -0.4, drift: 0.2, color: "accent", opacity: 0.9 },
    stars: { count: 1000, size: 0.015, fall: 0, drift: 0.01, color: "text", opacity: 0.7 },
  };

  function particles(kind, seed) {
    var spec = PARTICLES[kind];
    if (!spec) return null;
    var next = random(seed);
    var size = view(FOV, DISTANCE);
    var spanX = size.width * 1.3;
    var spanY = size.height * 1.3;
    var base = new Float32Array(spec.count * 3);
    var phase = new Float32Array(spec.count);
    for (var i = 0; i < spec.count; i++) {
      base[i * 3] = (next() - 0.5) * spanX;
      base[i * 3 + 1] = (next() - 0.5) * spanY;
      base[i * 3 + 2] = (next() - 0.2) * 2.5;
      phase[i] = next() * Math.PI * 2;
    }
    var positions = new Float32Array(base);
    var geometry = new THREE.BufferGeometry();
    geometry.setAttribute("position", new THREE.BufferAttribute(positions, 3));
    var material = new THREE.PointsMaterial({ color: color(spec.color), size: spec.size, transparent: true, opacity: spec.opacity, depthWrite: false });
    var points = new THREE.Points(geometry, material);
    return {
      object: points,
      update: function (t) {
        for (var j = 0; j < spec.count; j++) {
          var y = base[j * 3 + 1] - spec.fall * t;
          y = ((y + spanY / 2) % spanY + spanY) % spanY - spanY / 2;
          positions[j * 3] = base[j * 3] + Math.sin(phase[j] + t * 0.7) * spec.drift;
          positions[j * 3 + 1] = y;
        }
        geometry.attributes.position.needsUpdate = true;
      },
    };
  }

  // Camera moves of the templates: the position for a scene progress p (0 … 1), always inside the image plane's margin.
  var MOVES = {
    "push-in": function (c, p) { c.position.set(0, 0, DISTANCE - 0.9 * ease(p)); },
    "pull-out": function (c, p) { c.position.set(0, 0, DISTANCE - 0.9 + 0.9 * ease(p)); },
    "pan-left": function (c, p) { c.position.set(view().width * (0.09 - 0.18 * ease(p)), 0, DISTANCE - 0.3); },
    "pan-right": function (c, p) { c.position.set(view().width * (-0.09 + 0.18 * ease(p)), 0, DISTANCE - 0.3); },
    "rise": function (c, p) { c.position.set(0, view().height * (-0.07 + 0.14 * ease(p)), DISTANCE - 0.3); },
    "orbit": function (c, p) {
      var angle = (ease(p) - 0.5) * 0.18;
      c.position.set(Math.sin(angle) * (DISTANCE - 0.6), 0, Math.cos(angle) * (DISTANCE - 0.6));
      c.lookAt(0, 0, 0);
    },
  };
  var MOVE_ORDER = ["push-in", "pan-left", "rise", "pull-out", "pan-right", "orbit"];
  var LIGHTS = { warm: "#ffb070", cool: "#80b4ff", neutral: "#ffffff" };
  var SHAPES = ["orbs", "cubes", "rings", "none"];

  function pick(value, allowed, fallback) {
    return allowed.indexOf(value) >= 0 ? value : fallback;
  }

  function amount(value, low, high, fallback) {
    var n = Number(value);
    return isFinite(n) ? clamp(n, low, high) : fallback;
  }

  function shapeGeometry(kind) {
    if (kind === "cubes") return new THREE.BoxGeometry(0.7, 0.7, 0.7);
    if (kind === "rings") return new THREE.TorusGeometry(0.45, 0.14, 16, 48);
    return new THREE.SphereGeometry(0.4, 32, 16);
  }

  // A floating group of simple shapes in the palette's colours (a scene without an image).
  function shapeField(kind, light, seed) {
    var group = new THREE.Group();
    if (kind === "none") return { object: group, update: function () {} };
    var next = random(seed);
    var size = view(FOV, DISTANCE);
    var geometry = shapeGeometry(kind);
    var names = ["accent", "accent2", "text"];
    var items = [];
    for (var i = 0; i < 9; i++) {
      var material = new THREE.MeshStandardMaterial({ color: color(names[i % names.length]), roughness: 0.5, metalness: 0.1 });
      var mesh = new THREE.Mesh(geometry, material);
      mesh.position.set((next() - 0.5) * size.width * 0.8, (next() - 0.5) * size.height * 0.7, (next() - 0.5) * 2);
      var scale = (0.6 + next() * 0.9) * Math.min(size.width, size.height) / 4.5;
      mesh.scale.set(scale, scale, scale);
      items.push({ mesh: mesh, y: mesh.position.y, spin: 0.2 + next() * 0.6, bob: next() * Math.PI * 2 });
      group.add(mesh);
    }
    group.add(new THREE.AmbientLight(0xffffff, 0.55));
    var key = new THREE.DirectionalLight(new THREE.Color(LIGHTS[light]), 1.6);
    key.position.set(2, 3, 4);
    group.add(key);
    return {
      object: group,
      update: function (t) {
        items.forEach(function (item) {
          item.mesh.rotation.set(t * item.spin, t * item.spin * 0.7, 0);
          item.mesh.position.y = item.y + Math.sin(item.bob + t * 0.8) * 0.12;
        });
      },
    };
  }

  // The strict mode: the model only chooses these settings per scene; everything is drawn by the app's tested code below.
  function video(spec) {
    var settings = spec || {};
    var chosen = Array.isArray(settings.scenes) ? settings.scenes : [];
    var seed = Math.floor(amount(settings.seed, 0, 1000000, 7));
    var r = renderer();
    var cam = camera(FOV);
    var world = new THREE.Scene();
    var background = color("background");
    var layers = scenes.map(function (scene, index) {
      var s = chosen[index] || {};
      var light = pick(s.light, Object.keys(LIGHTS), "neutral");
      var layer = {
        group: new THREE.Group(),
        move: MOVES[pick(s.camera, Object.keys(MOVES), MOVE_ORDER[index % MOVE_ORDER.length])],
        fog: amount(s.fog, 0, 0.6, 0.15),
        parts: [],
        heading: null,
        scene: scene,
      };
      if (scene.image) {
        layer.group.add(imagePlane(scene.image));
        if (light !== "neutral") {
          var tint = new THREE.Mesh(new THREE.PlaneGeometry(view().width * 1.3, view().height * 1.3),
            new THREE.MeshBasicMaterial({ color: new THREE.Color(LIGHTS[light]), transparent: true, opacity: 0.1, depthWrite: false }));
          tint.position.z = 0.05;
          layer.group.add(tint);
        }
      } else {
        layer.parts.push(shapeField(pick(s.shapes, SHAPES, "orbs"), light, seed + index * 97));
      }
      var dust = particles(pick(s.particles, Object.keys(PARTICLES).concat(["none"]), "none"), seed + index * 31);
      if (dust) layer.parts.push(dust);
      layer.parts.forEach(function (part) { layer.group.add(part.object); });
      layer.group.visible = false;
      world.add(layer.group);
      var words = index === 0 ? input.title : (scene.image ? "" : scene.visual);
      if (words) {
        layer.heading = title(words);
        layer.heading.style.opacity = "0";
      }
      return layer;
    });
    world.fog = new THREE.Fog(background, 0, 1000);

    window.renderFrame = function (t) {
      var now = sceneAt(t);
      layers.forEach(function (layer, i) {
        var on = i === now.index;
        layer.group.visible = on;
        if (layer.heading) {
          var local = t - layer.scene.startSeconds;
          var fadeIn = clamp((local - 0.2) / 0.5, 0, 1);
          var fadeOut = clamp((layer.scene.durationSeconds - local) / 0.4, 0, 1);
          layer.heading.style.opacity = on ? String(ease(Math.min(fadeIn, fadeOut))) : "0";
        }
      });
      var layer = layers[now.index];
      if (layer) {
        cam.rotation.set(0, 0, 0);
        layer.move(cam, now.progress);
        layer.parts.forEach(function (part) { part.update(t - layer.scene.startSeconds); });
        world.fog.far = layer.fog > 0 ? cam.position.z / layer.fog : 1000;
        r.setClearColor(background, 1);
      }
      r.render(world, cam);
    };
  }

  // Called by the page after the model's file: follows the render's seeks ("hf-seek", the time in seconds) and draws the first frame.
  function start() {
    if (typeof window.renderFrame !== "function") return;
    var draw = window.renderFrame;
    var loaded = false;
    ready().then(function () { loaded = true; });
    window.addEventListener("hf-seek", function (event) {
      var detail = event && event.detail ? event.detail : {};
      var time = clamp(Number(detail.time) || 0, 0, duration);
      if (loaded || typeof detail.waitUntil !== "function") {
        draw(time);
        return;
      }

      // Pictures still loading: the render waits for this frame until they are there (waitUntil is called synchronously, as it must be).
      detail.waitUntil(ready().then(function () { draw(time); }));
    });
    window.__timelines = window.__timelines || {};
    if (!window.__timelines.concept && window.gsap) {
      var timeline = window.gsap.timeline({ paused: true });
      timeline.set({}, {}, duration);
      window.__timelines.concept = timeline;
    }
    draw(0);
  }

  window.TM3 = Object.freeze({
    renderer: renderer,
    camera: camera,
    view: view,
    texture: texture,
    imagePlane: imagePlane,
    random: random,
    color: color,
    css: css,
    ease: ease,
    clamp: clamp,
    sceneAt: sceneAt,
    title: title,
    particles: function (kind, seed) { return particles(kind, seed); },
    video: video,
    ready: ready,
    start: start,
  });
})();
