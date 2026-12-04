mergeInto(LibraryManager.library, {
  $FB: {
    version: '10.14.1',
    emailDomain: '@wdmtg.local',
    callback: 0,
    started: false,
    registering: false,
    auth: null,
    db: null,
    lastState: null,

    signedOut: function () {
      return { type: 'state', signedIn: false, uid: '', username: '', needsUsername: false };
    },

    send: function (message) {
      var callback = FB.callback;
      if (!callback) return;
      var json = JSON.stringify(message);
      var size = lengthBytesUTF8(json) + 1;
      var buffer = _malloc(size);
      stringToUTF8(json, buffer, size);
      {{{ makeDynCall('vi', 'callback') }}}(buffer);
      _free(buffer);
    },

    codeOf: function (error) {
      var code = error && error.code ? String(error.code) : '';
      if (code === 'wdmtg/username-taken' || code === 'auth/email-already-in-use') return 'username-taken';
      if (code === 'auth/invalid-credential' || code === 'auth/wrong-password' ||
          code === 'auth/user-not-found' || code === 'auth/invalid-login-credentials') return 'wrong-credentials';
      if (code === 'auth/weak-password') return 'weak-password';
      if (code === 'auth/popup-closed-by-user' || code === 'auth/cancelled-popup-request') return 'cancelled';
      if (code === 'auth/popup-blocked') return 'popup-blocked';
      if (code === 'auth/network-request-failed' || code === 'unavailable') return 'network';
      return 'unknown';
    },

    fail: function (error) {
      var code = FB.codeOf(error);
      if (code === 'unknown') console.error(error);
      FB.send({ type: 'error', code: code });
    },

    emailFor: function (name) {
      var clean = name.toLowerCase();
      return clean.indexOf('@') !== -1 ? clean : clean + FB.emailDomain;
    },

    load: function (done, fail) {
      if (typeof firebase !== 'undefined' && firebase.apps) { done(); return; }

      var base = 'https://www.gstatic.com/firebasejs/' + FB.version + '/';
      var files = ['firebase-app-compat.js', 'firebase-auth-compat.js', 'firebase-firestore-compat.js'];
      var index = 0;

      function next() {
        if (index >= files.length) { done(); return; }
        var tag = document.createElement('script');
        tag.src = base + files[index++];
        tag.onload = next;
        tag.onerror = fail;
        document.head.appendChild(tag);
      }

      next();
    },

    // Firestore timestamp to unix milliseconds, 0 if it isn't one.
    millis: function (stamp) {
      return stamp && typeof stamp.toMillis === 'function' ? stamp.toMillis() : 0;
    },

    // When the account was made, from Firebase Auth.
    authCreated: function (user) {
      var time = user.metadata && user.metadata.creationTime ? Date.parse(user.metadata.creationTime) : NaN;
      return isNaN(time) ? Date.now() : time;
    },

    // The boards reset at UTC midnight, and the week starts on Monday.
    dayKey: function (date) {
      return date.toISOString().slice(0, 10);
    },

    weekKey: function (date) {
      var monday = new Date(Date.UTC(date.getUTCFullYear(), date.getUTCMonth(), date.getUTCDate()));
      monday.setUTCDate(monday.getUTCDate() - (monday.getUTCDay() + 6) % 7);
      return FB.dayKey(monday);
    },

    boardName: function (period) {
      var now = new Date();
      if (period === 'daily') return 'daily-' + FB.dayKey(now);
      if (period === 'weekly') return 'weekly-' + FB.weekKey(now);
      return 'alltime';
    },

    entries: function (period) {
      return FB.db.collection('leaderboards').doc(FB.boardName(period)).collection('entries');
    },

    // Tickets and achievements go to the public profile. A failure here never breaks the save.
    publish: function (user, snapshot) {
      return FB.db.collection('profiles').doc(user.uid).set({
        uid: user.uid,
        tickets: snapshot.tickets || 0,
        achievements: snapshot.achievements || []
      }, { merge: true }).catch(function (error) {
        console.warn(error);
      });
    },

    // Keeps the public profile up to date. A failure here never blocks the sign in.
    touch: function (user, data) {
      var update = {
        uid: user.uid,
        lastSeen: firebase.firestore.FieldValue.serverTimestamp()
      };

      if (!data.createdAt) {
        update.createdAt = firebase.firestore.Timestamp.fromMillis(FB.authCreated(user));
      }

      return FB.db.collection('profiles').doc(user.uid).set(update, { merge: true }).catch(function (error) {
        console.warn(error);
      });
    },

    push: function (user) {
      if (!user) {
        FB.lastState = FB.signedOut();
        FB.send(FB.lastState);
        return Promise.resolve();
      }

      return FB.db.collection('profiles').doc(user.uid).get().then(function (snap) {
        var data = snap.exists ? snap.data() : {};
        var name = data.username ? data.username : '';
        var joined = FB.millis(data.createdAt) || FB.authCreated(user);

        FB.lastState = {
          type: 'state',
          signedIn: true,
          uid: user.uid,
          username: name,
          needsUsername: name === '',
          joinedAt: joined,
          lastSeen: Date.now()
        };
        FB.send(FB.lastState);

        // Only accounts with a username have a public profile.
        if (name !== '') FB.touch(user, data);
      }, function (error) {
        FB.fail(error);
        FB.lastState = FB.signedOut();
        FB.send(FB.lastState);
      });
    },

    claim: function (user, name) {
      var nameRef = FB.db.collection('usernames').doc(name.toLowerCase());
      var profileRef = FB.db.collection('profiles').doc(user.uid);

      return FB.db.runTransaction(function (tx) {
        return tx.get(nameRef).then(function (snap) {
          if (snap.exists) throw { code: 'wdmtg/username-taken' };
          tx.set(nameRef, { uid: user.uid });
          tx.set(profileRef, { uid: user.uid, username: name }, { merge: true });
        });
      });
    }
  },

  FirebaseInit__deps: ['$FB'],
  FirebaseInit: function (configPtr, callback) {
    FB.callback = callback;

    if (FB.started) {
      if (FB.lastState) FB.send(FB.lastState);
      return;
    }
    FB.started = true;

    var config = JSON.parse(UTF8ToString(configPtr));

    FB.load(function () {
      firebase.initializeApp(config);
      FB.auth = firebase.auth();
      FB.db = firebase.firestore();
      FB.auth.onAuthStateChanged(function (user) {
        if (FB.registering) return;
        FB.push(user);
      });
    }, function () {
      FB.started = false;
      FB.send({ type: 'error', code: 'network' });
      FB.lastState = FB.signedOut();
      FB.send(FB.lastState);
    });
  },

  FirebaseRegister__deps: ['$FB'],
  FirebaseRegister: function (namePtr, passwordPtr) {
    var name = UTF8ToString(namePtr);
    var password = UTF8ToString(passwordPtr);

    FB.registering = true;

    FB.auth.createUserWithEmailAndPassword(FB.emailFor(name), password).then(function (cred) {
      return FB.claim(cred.user, name).then(function () {
        return cred.user;
      }, function (error) {
        return cred.user.delete().then(function () { throw error; }, function () { throw error; });
      });
    }).then(function (user) {
      FB.registering = false;
      return FB.push(user);
    }).catch(function (error) {
      FB.registering = false;
      FB.fail(error);
      FB.push(FB.auth.currentUser);
    });
  },

  FirebaseLogin__deps: ['$FB'],
  FirebaseLogin: function (namePtr, passwordPtr) {
    var name = UTF8ToString(namePtr);
    var password = UTF8ToString(passwordPtr);

    FB.auth.signInWithEmailAndPassword(FB.emailFor(name), password).catch(FB.fail);
  },

  FirebaseGoogle__deps: ['$FB'],
  FirebaseGoogle: function () {
    var provider = new firebase.auth.GoogleAuthProvider();
    FB.auth.signInWithPopup(provider).catch(FB.fail);
  },

  FirebaseClaim__deps: ['$FB'],
  FirebaseClaim: function (namePtr) {
    var name = UTF8ToString(namePtr);
    var user = FB.auth.currentUser;

    if (!user) { FB.fail({ code: 'unknown' }); return; }

    FB.claim(user, name).then(function () {
      return FB.push(user);
    }).catch(function (error) {
      FB.fail(error);
    });
  },

  FirebaseLogout__deps: ['$FB'],
  FirebaseLogout: function () {
    FB.auth.signOut().catch(FB.fail);
  },

  // The whole save is one JSON text inside the document saves/{uid}.
  FirebaseSaveGet__deps: ['$FB'],
  FirebaseSaveGet: function () {
    var user = FB.auth.currentUser;

    if (!user) { FB.fail({ code: 'unknown' }); return; }

    FB.db.collection('saves').doc(user.uid).get().then(function (snap) {
      var data = snap.exists && snap.data().data ? snap.data().data : '';
      FB.send({ type: 'save', exists: snap.exists, data: data });
    }).catch(FB.fail);
  },

  FirebaseSaveSet__deps: ['$FB'],
  FirebaseSaveSet: function (jsonPtr) {
    var json = UTF8ToString(jsonPtr);
    var user = FB.auth.currentUser;

    if (!user) { FB.fail({ code: 'unknown' }); return; }

    var snapshot = {};
    try { snapshot = JSON.parse(json) || {}; } catch (error) { snapshot = {}; }

    FB.db.collection('saves').doc(user.uid).set({
      data: json,
      updatedAt: firebase.firestore.FieldValue.serverTimestamp()
    }).then(function () {
      // The public part goes before the answer, because a logout right after would cut the session.
      return FB.publish(user, snapshot);
    }).then(function () {
      FB.send({ type: 'saved' });
    }).catch(FB.fail);
  },

  // Adds what was earned to the daily, weekly and all time boards of this player.
  FirebaseLeaderboardAdd__deps: ['$FB'],
  FirebaseLeaderboardAdd: function (namePtr, amount) {
    var user = FB.auth ? FB.auth.currentUser : null;
    if (!user || !FB.db) return;

    var name = UTF8ToString(namePtr);
    var batch = FB.db.batch();

    ['daily', 'weekly', 'alltime'].forEach(function (period) {
      batch.set(FB.entries(period).doc(user.uid), {
        uid: user.uid,
        username: name,
        earned: firebase.firestore.FieldValue.increment(amount)
      }, { merge: true });
    });

    batch.commit().catch(function (error) {
      console.warn(error);
    });
  },

  FirebaseLeaderboardGet__deps: ['$FB'],
  FirebaseLeaderboardGet: function (periodPtr) {
    var period = UTF8ToString(periodPtr);

    if (!FB.db) {
      FB.send({ type: 'leaderboard', period: period, failed: true, entries: [] });
      return;
    }

    FB.entries(period).orderBy('earned', 'desc').limit(10).get().then(function (snap) {
      var entries = [];
      snap.forEach(function (doc) {
        var data = doc.data();
        entries.push({ uid: data.uid || doc.id, username: data.username || '', earned: data.earned || 0 });
      });
      FB.send({ type: 'leaderboard', period: period, failed: false, entries: entries });
    }).catch(function (error) {
      console.warn(error);
      FB.send({ type: 'leaderboard', period: period, failed: true, entries: [] });
    });
  },

  FirebaseProfileGet__deps: ['$FB'],
  FirebaseProfileGet: function (uidPtr) {
    var uid = UTF8ToString(uidPtr);

    function answer(failed, exists, data) {
      FB.send({
        type: 'profile',
        uid: uid,
        failed: failed,
        exists: exists,
        username: data.username || '',
        tickets: data.tickets || 0,
        joinedAt: FB.millis(data.createdAt),
        lastSeen: FB.millis(data.lastSeen),
        achievements: data.achievements || []
      });
    }

    if (!FB.db) { answer(true, false, {}); return; }

    FB.db.collection('profiles').doc(uid).get().then(function (snap) {
      answer(false, snap.exists, snap.exists ? snap.data() : {});
    }).catch(function (error) {
      console.warn(error);
      answer(true, false, {});
    });
  }
});