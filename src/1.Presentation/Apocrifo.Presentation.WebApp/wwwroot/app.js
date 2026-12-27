(() => {
    "use strict";

    const storageKey = "apocrifo.sound";
    let enabled = readEnabled();
    let audioContext = null;

    function readEnabled() {
        try {
            return window.localStorage.getItem(storageKey) !== "off";
        } catch {
            return true;
        }
    }

    function saveEnabled() {
        try {
            window.localStorage.setItem(storageKey, enabled ? "on" : "off");
        } catch {
            // El almacenamiento local puede no estar disponible en modo privado.
        }
    }

    function updateToggle() {
        document.querySelectorAll("[data-sound-toggle]").forEach((button) => {
            button.setAttribute("aria-pressed", enabled ? "true" : "false");
            button.setAttribute(
                "aria-label",
                enabled ? "Silenciar sonido" : "Activar sonido");
            button.textContent = enabled ? "Sonido: activado" : "Sonido: silenciado";
        });
    }

    function getContext() {
        if (!enabled) {
            return null;
        }

        const AudioContextClass = window.AudioContext || window.webkitAudioContext;
        if (!AudioContextClass) {
            return null;
        }

        if (!audioContext) {
            audioContext = new AudioContextClass();
        }

        if (audioContext.state === "suspended") {
            audioContext.resume().catch(() => {});
        }

        return audioContext;
    }

    function tone(frequency, duration, type, volume, slideTo) {
        const context = getContext();
        if (!context) {
            return;
        }

        const now = context.currentTime;
        const oscillator = context.createOscillator();
        const gain = context.createGain();

        oscillator.type = type;
        oscillator.frequency.setValueAtTime(frequency, now);
        if (slideTo) {
            oscillator.frequency.exponentialRampToValueAtTime(slideTo, now + duration);
        }

        gain.gain.setValueAtTime(volume, now);
        gain.gain.exponentialRampToValueAtTime(0.0001, now + duration);
        oscillator.connect(gain).connect(context.destination);
        oscillator.start(now);
        oscillator.stop(now + duration);
    }

    function noise(duration, volume, cutoff) {
        const context = getContext();
        if (!context) {
            return;
        }

        const now = context.currentTime;
        const buffer = context.createBuffer(
            1,
            Math.max(1, Math.floor(context.sampleRate * duration)),
            context.sampleRate);
        const data = buffer.getChannelData(0);
        for (let index = 0; index < data.length; index++) {
            data[index] = (Math.random() * 2) - 1;
        }

        const source = context.createBufferSource();
        const filter = context.createBiquadFilter();
        const gain = context.createGain();

        source.buffer = buffer;
        filter.type = "lowpass";
        filter.frequency.value = cutoff;
        gain.gain.setValueAtTime(volume, now);
        gain.gain.exponentialRampToValueAtTime(0.0001, now + duration);
        source.connect(filter).connect(gain).connect(context.destination);
        source.start(now);
    }

    function playFlip() {
        noise(0.09, 0.06, 1400);
        tone(520, 0.11, "triangle", 0.035, 260);
    }

    function playSeal() {
        tone(150, 0.16, "sine", 0.09, 70);
        noise(0.05, 0.045, 500);
    }

    function playToggle() {
        tone(enabled ? 620 : 320, 0.08, "triangle", 0.035);
    }

    document.addEventListener("click", (event) => {
        const toggle = event.target.closest("[data-sound-toggle]");
        if (toggle) {
            const nextEnabled = !enabled;
            if (nextEnabled) {
                enabled = true;
                playToggle();
            } else {
                playToggle();
                enabled = false;
            }

            saveEnabled();
            updateToggle();
            return;
        }

        const play = event.target.closest(".choice-card .play");
        if (play) {
            playSeal();
            return;
        }

        const card = event.target.closest(".choice-card");
        if (card) {
            playFlip();
        }
    });

    document.addEventListener("keydown", (event) => {
        if (event.key !== "Enter" && event.key !== " ") {
            return;
        }

        if (event.target.closest(".play")) {
            return;
        }

        const card = event.target.closest(".choice-card");
        if (card) {
            playFlip();
        }
    });

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", updateToggle);
    } else {
        updateToggle();
    }
})();
