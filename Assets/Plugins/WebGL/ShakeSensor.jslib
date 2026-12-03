mergeInto(LibraryManager.library, {
  ShakeSensor_Start: function () {
    if (window.__shakeSensor) return;

    var sensor = { ready: false, x: 0, y: 0, z: 0, listening: false };
    window.__shakeSensor = sensor;

    if (typeof window.DeviceMotionEvent === 'undefined') return;

    // Unity reads the accelerometer in g, so this keeps the same scale.
    var G = 9.80665;

    function onMotion(e) {
      var a = e.accelerationIncludingGravity;
      if (!a || a.x === null || a.y === null || a.z === null) return;

      sensor.x = a.x / G;
      sensor.y = a.y / G;
      sensor.z = a.z / G;
      sensor.ready = true;
    }

    function listen() {
      if (sensor.listening) return;
      sensor.listening = true;
      window.addEventListener('devicemotion', onMotion);
    }

    // Android and desktop browsers don't ask for anything.
    if (typeof DeviceMotionEvent.requestPermission !== 'function') {
      listen();
      return;
    }

    // iOS only accepts the request from inside a real touch or click.
    var asking = false;

    function stopAsking() {
      document.removeEventListener('touchend', ask, true);
      document.removeEventListener('click', ask, true);
    }

    function ask() {
      if (asking) return;
      asking = true;

      DeviceMotionEvent.requestPermission().then(function (state) {
        if (state === 'granted') listen();
        stopAsking();
      }).catch(function () {
        asking = false;
      });
    }

    document.addEventListener('touchend', ask, true);
    document.addEventListener('click', ask, true);
  },

  ShakeSensor_HasData: function () {
    return window.__shakeSensor && window.__shakeSensor.ready ? 1 : 0;
  },

  ShakeSensor_GetX: function () {
    return window.__shakeSensor ? window.__shakeSensor.x : 0;
  },

  ShakeSensor_GetY: function () {
    return window.__shakeSensor ? window.__shakeSensor.y : 0;
  },

  ShakeSensor_GetZ: function () {
    return window.__shakeSensor ? window.__shakeSensor.z : 0;
  }
});