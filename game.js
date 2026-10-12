// Block Blast Rocket - Canvas Game Engine
(function() {
    const canvas = document.getElementById('gameCanvas');
    const ctx = canvas.getContext('2d');

    // UI Elements
    const scoreText = document.getElementById('scoreText');
    const coinsText = document.getElementById('coinsText');
    const highScoreText = document.getElementById('highScoreText');
    const roundTitle = document.getElementById('roundTitle');
    const movesText = document.getElementById('movesText');
    const boosterCount = document.getElementById('boosterCount');
    const btnRestart = document.getElementById('btnRestart');
    const btnClose = document.getElementById('btnClose');
    const btnRocketBooster = document.getElementById('btnRocketBooster');

    const gameModal = document.getElementById('gameModal');
    const modalTitle = document.getElementById('modalTitle');
    const modalMessage = document.getElementById('modalMessage');
    const finalScore = document.getElementById('finalScore');
    const earnedCoins = document.getElementById('earnedCoins');
    const btnNextRound = document.getElementById('btnNextRound');

    // Game Config
    const COLS = 7;
    const ROWS = 7;
    let CELL_SIZE = 54;
    let PADDING = 8;
    let OFFSET_X = 10;
    let OFFSET_Y = 80;

    // Game State
    let score = 192;
    let coins = 150;
    let highScore = localStorage.getItem('block_blast_high') ? parseInt(localStorage.getItem('block_blast_high')) : 1401;
    let round = 2;
    let moves = 13;
    let boosters = 4;
    let isAnimating = false;

    // Block Types & Palette
    const BLOCK_TYPES = [
        { id: 'yellow', name: 'Vàng', main: '#ffc107', top: '#ffe082', border: '#ffa000', glow: '#fff176' },
        { id: 'red', name: 'Đỏ', main: '#e53935', top: '#ef5350', border: '#c62828', glow: '#ff8a80' },
        { id: 'purple', name: 'Tím', main: '#8e24aa', top: '#ab47bc', border: '#6a1b9a', glow: '#ea80fc' },
        { id: 'silver', name: 'Bạc', main: '#cfd8dc', top: '#eceff1', border: '#90a4ae', glow: '#ffffff' }
    ];

    // Grid Data: matrix of { type, yPos, targetYPos, scale, opacity }
    let grid = [];
    // Rockets on top row: array of { col, coinVal, launched }
    let rockets = [
        { col: 1, val: 1 },
        { col: 3, val: 1 },
        { col: 4, val: 2 },
        { col: 5, val: 2 }
    ];

    // Visual Effects
    let particles = [];
    let lasers = []; // { row, alpha, timer }
    let flyingRockets = []; // { x, y, vy, col }
    let floatingTexts = []; // { x, y, text, alpha, vy }

    // Audio Synthesizer (Web Audio API)
    let audioCtx = null;
    function initAudio() {
        if (!audioCtx) {
            audioCtx = new (window.AudioContext || window.webkitAudioContext)();
        }
        if (audioCtx.state === 'suspended') {
            audioCtx.resume();
        }
    }

    function playSound(type) {
        try {
            initAudio();
            if (!audioCtx) return;
            const now = audioCtx.currentTime;

            if (type === 'blast') {
                const osc = audioCtx.createOscillator();
                const gain = audioCtx.createGain();
                osc.type = 'triangle';
                osc.frequency.setValueAtTime(320, now);
                osc.frequency.exponentialRampToValueAtTime(80, now + 0.15);
                gain.gain.setValueAtTime(0.3, now);
                gain.gain.exponentialRampToValueAtTime(0.01, now + 0.15);
                osc.connect(gain);
                gain.connect(audioCtx.destination);
                osc.start(now);
                osc.stop(now + 0.15);
            } else if (type === 'laser') {
                const osc = audioCtx.createOscillator();
                const gain = audioCtx.createGain();
                osc.type = 'sawtooth';
                osc.frequency.setValueAtTime(800, now);
                osc.frequency.linearRampToValueAtTime(200, now + 0.25);
                gain.gain.setValueAtTime(0.25, now);
                gain.gain.linearRampToValueAtTime(0.01, now + 0.25);
                osc.connect(gain);
                gain.connect(audioCtx.destination);
                osc.start(now);
                osc.stop(now + 0.25);
            } else if (type === 'rocket') {
                const osc = audioCtx.createOscillator();
                const gain = audioCtx.createGain();
                osc.type = 'sine';
                osc.frequency.setValueAtTime(150, now);
                osc.frequency.exponentialRampToValueAtTime(600, now + 0.3);
                gain.gain.setValueAtTime(0.3, now);
                gain.gain.linearRampToValueAtTime(0.01, now + 0.3);
                osc.connect(gain);
                gain.connect(audioCtx.destination);
                osc.start(now);
                osc.stop(now + 0.3);
            } else if (type === 'win') {
                [400, 523, 659, 784].forEach((freq, i) => {
                    const osc = audioCtx.createOscillator();
                    const gain = audioCtx.createGain();
                    osc.frequency.setValueAtTime(freq, now + i * 0.08);
                    gain.gain.setValueAtTime(0.2, now + i * 0.08);
                    gain.gain.exponentialRampToValueAtTime(0.01, now + i * 0.08 + 0.2);
                    osc.connect(gain);
                    gain.connect(audioCtx.destination);
                    osc.start(now + i * 0.08);
                    osc.stop(now + i * 0.08 + 0.2);
                });
            }
        } catch(e) {}
    }

    // Canvas Resize Handling
    function resizeCanvas() {
        const wrapper = canvas.parentElement;
        const width = Math.min(wrapper.clientWidth, 400);
        canvas.width = width * window.devicePixelRatio;
        canvas.height = (width * 1.3) * window.devicePixelRatio;
        ctx.scale(window.devicePixelRatio, window.devicePixelRatio);

        CELL_SIZE = Math.floor((width - 20) / COLS);
        PADDING = 4;
        OFFSET_X = Math.floor((width - (COLS * CELL_SIZE)) / 2);
        OFFSET_Y = 85;
    }

    // Initialize Grid
    function initGame() {
        grid = [];
        for (let r = 0; r < ROWS; r++) {
            grid[r] = [];
            for (let c = 0; c < COLS; c++) {
                const randomType = BLOCK_TYPES[Math.floor(Math.random() * BLOCK_TYPES.length)];
                grid[r][c] = {
                    type: randomType,
                    yPos: r,
                    targetYPos: r,
                    scale: 1,
                    opacity: 1
                };
            }
        }
        updateUI();
    }

    function updateUI() {
        scoreText.textContent = score;
        coinsText.textContent = coins;
        highScoreText.textContent = highScore;
        roundTitle.textContent = `MÀN ${round}`;
        movesText.textContent = moves;
        boosterCount.textContent = boosters;
    }

    // Render Function
    function render() {
        const width = canvas.width / window.devicePixelRatio;
        const height = canvas.height / window.devicePixelRatio;

        ctx.clearRect(0, 0, width, height);

        // Grid Background Board
        ctx.fillStyle = '#100b2b';
        ctx.strokeStyle = '#221950';
        ctx.lineWidth = 3;
        ctx.beginPath();
        ctx.roundRect(OFFSET_X - 6, OFFSET_Y - 6, COLS * CELL_SIZE + 12, ROWS * CELL_SIZE + 12, 16);
        ctx.fill();
        ctx.stroke();

        // Draw Rockets on top
        rockets.forEach(r => {
            const rx = OFFSET_X + r.col * CELL_SIZE + CELL_SIZE / 2;
            const ry = OFFSET_Y - 26;

            // Rocket Body
            ctx.fillStyle = '#e53935';
            ctx.beginPath();
            ctx.moveTo(rx, ry - 22);
            ctx.lineTo(rx + 14, ry + 8);
            ctx.lineTo(rx - 14, ry + 8);
            ctx.closePath();
            ctx.fill();

            ctx.fillStyle = '#c62828';
            ctx.fillRect(rx - 12, ry + 8, 24, 12);

            // Coin Badge on Rocket
            ctx.fillStyle = '#ffcc00';
            ctx.strokeStyle = '#b78100';
            ctx.lineWidth = 2;
            ctx.beginPath();
            ctx.arc(rx, ry + 4, 10, 0, Math.PI * 2);
            ctx.fill();
            ctx.stroke();

            ctx.fillStyle = '#000000';
            ctx.font = '900 12px Outfit, sans-serif';
            ctx.textAlign = 'center';
            ctx.textBaseline = 'middle';
            ctx.fillText(r.val.toString(), rx, ry + 4);
        });

        // Update & Render Grid Blocks
        for (let r = 0; r < ROWS; r++) {
            for (let c = 0; c < COLS; c++) {
                const b = grid[r][c];
                if (!b) continue;

                // Animate Y position for drop physics
                if (b.yPos < b.targetYPos) {
                    b.yPos += (b.targetYPos - b.yPos) * 0.25;
                    if (Math.abs(b.targetYPos - b.yPos) < 0.02) b.yPos = b.targetYPos;
                }

                const bx = OFFSET_X + c * CELL_SIZE + PADDING;
                const by = OFFSET_Y + b.yPos * CELL_SIZE + PADDING;
                const bw = CELL_SIZE - PADDING * 2;
                const bh = CELL_SIZE - PADDING * 2;

                ctx.save();
                ctx.globalAlpha = b.opacity;

                // Block Shadow
                ctx.fillStyle = 'rgba(0, 0, 0, 0.4)';
                ctx.beginPath();
                ctx.roundRect(bx + 2, by + 4, bw, bh, 10);
                ctx.fill();

                // Main Faceted Cube
                ctx.fillStyle = b.type.main;
                ctx.strokeStyle = b.type.border;
                ctx.lineWidth = 2;
                ctx.beginPath();
                ctx.roundRect(bx, by, bw, bh, 10);
                ctx.fill();
                ctx.stroke();

                // Top Gloss Highlight
                ctx.fillStyle = b.type.top;
                ctx.beginPath();
                ctx.moveTo(bx + 4, by + 4);
                ctx.lineTo(bx + bw - 4, by + 4);
                ctx.lineTo(bx + bw - 8, by + 12);
                ctx.lineTo(bx + 8, by + 12);
                ctx.closePath();
                ctx.fill();

                // Diamond Cut Facet Overlay
                ctx.strokeStyle = b.type.glow;
                ctx.lineWidth = 1;
                ctx.beginPath();
                ctx.moveTo(bx + 8, by + 12);
                ctx.lineTo(bx + bw / 2, by + bh / 2);
                ctx.lineTo(bx + bw - 8, by + 12);
                ctx.stroke();

                ctx.restore();
            }
        }

        // Render Lasers (Horizontal Plasma Beam)
        for (let i = lasers.length - 1; i >= 0; i--) {
            const l = lasers[i];
            const ly = OFFSET_Y + l.row * CELL_SIZE + CELL_SIZE / 2;

            ctx.save();
            ctx.shadowBlur = 20;
            ctx.shadowColor = '#ff2255';
            ctx.strokeStyle = `rgba(255, 60, 100, ${l.alpha})`;
            ctx.lineWidth = 16;
            ctx.beginPath();
            ctx.moveTo(0, ly);
            ctx.lineTo(width, ly);
            ctx.stroke();

            // Inner Core Laser Beam
            ctx.strokeStyle = `rgba(255, 255, 255, ${l.alpha})`;
            ctx.lineWidth = 6;
            ctx.beginPath();
            ctx.moveTo(0, ly);
            ctx.lineTo(width, ly);
            ctx.stroke();

            ctx.restore();

            l.alpha -= 0.05;
            if (l.alpha <= 0) lasers.splice(i, 1);
        }

        // Render Flying Rockets
        for (let i = flyingRockets.length - 1; i >= 0; i--) {
            const fr = flyingRockets[i];
            fr.y += fr.vy;

            // Rocket Body
            ctx.fillStyle = '#ff1744';
            ctx.beginPath();
            ctx.arc(fr.x, fr.y, 14, 0, Math.PI * 2);
            ctx.fill();

            // Fire Trail Particle
            particles.push({
                x: fr.x + (Math.random() * 8 - 4),
                y: fr.y + 15,
                vx: Math.random() * 2 - 1,
                vy: Math.random() * 3 + 2,
                color: '#ff9100',
                size: Math.random() * 6 + 3,
                life: 1
            });

            if (fr.y < -50) flyingRockets.splice(i, 1);
        }

        // Render Particles
        for (let i = particles.length - 1; i >= 0; i--) {
            const p = particles[i];
            p.x += p.vx;
            p.y += p.vy;
            p.life -= 0.04;

            if (p.life <= 0) {
                particles.splice(i, 1);
                continue;
            }

            ctx.save();
            ctx.globalAlpha = p.life;
            ctx.fillStyle = p.color;
            ctx.beginPath();
            ctx.arc(p.x, p.y, p.size, 0, Math.PI * 2);
            ctx.fill();
            ctx.restore();
        }

        // Render Floating Texts
        for (let i = floatingTexts.length - 1; i >= 0; i--) {
            const ft = floatingTexts[i];
            ft.y += ft.vy;
            ft.alpha -= 0.02;

            if (ft.alpha <= 0) {
                floatingTexts.splice(i, 1);
                continue;
            }

            ctx.save();
            ctx.globalAlpha = ft.alpha;
            ctx.fillStyle = '#ffea00';
            ctx.strokeStyle = '#000';
            ctx.lineWidth = 3;
            ctx.font = '900 22px Outfit, sans-serif';
            ctx.textAlign = 'center';
            ctx.strokeText(ft.text, ft.x, ft.y);
            ctx.fillText(ft.text, ft.x, ft.y);
            ctx.restore();
        }

        requestAnimationFrame(render);
    }

    // Match-2 Flood Fill Algorithm
    function getConnectedBlocks(startR, startC, targetType) {
        const result = [];
        const visited = Array(ROWS).fill(false).map(() => Array(COLS).fill(false));
        const queue = [{ r: startR, c: startC }];
        visited[startR][startC] = true;

        while (queue.length > 0) {
            const curr = queue.shift();
            result.push(curr);

            const neighbors = [
                { r: curr.r + 1, c: curr.c },
                { r: curr.r - 1, c: curr.c },
                { r: curr.r, c: curr.c + 1 },
                { r: curr.r, c: curr.c - 1 }
            ];

            for (const n of neighbors) {
                if (n.r >= 0 && n.r < ROWS && n.c >= 0 && n.c < COLS) {
                    if (!visited[n.r][n.c] && grid[n.r][n.c] && grid[n.r][n.c].type.id === targetType.id) {
                        visited[n.r][n.c] = true;
                        queue.push(n);
                    }
                }
            }
        }
        return result;
    }

    // Handle Tap on Grid
    function handleTap(e) {
        if (isAnimating || moves <= 0) return;
        initAudio();

        const rect = canvas.getBoundingClientRect();
        const clientX = e.touches ? e.touches[0].clientX : e.clientX;
        const clientY = e.touches ? e.touches[0].clientY : e.clientY;

        const touchX = (clientX - rect.left) * (canvas.width / rect.width / window.devicePixelRatio);
        const touchY = (clientY - rect.top) * (canvas.height / rect.height / window.devicePixelRatio);

        const col = Math.floor((touchX - OFFSET_X) / CELL_SIZE);
        const row = Math.floor((touchY - OFFSET_Y) / CELL_SIZE);

        if (row >= 0 && row < ROWS && col >= 0 && col < COLS && grid[row][col]) {
            const connected = getConnectedBlocks(row, col, grid[row][col].type);

            if (connected.length >= 2) {
                isAnimating = true;
                moves--;
                const earned = connected.length * 10;
                score += earned;

                if (score > highScore) {
                    highScore = score;
                    localStorage.setItem('block_blast_high', highScore);
                }

                updateUI();
                playSound('blast');

                // Spawn floating score text
                floatingTexts.push({
                    x: OFFSET_X + col * CELL_SIZE + CELL_SIZE / 2,
                    y: OFFSET_Y + row * CELL_SIZE,
                    text: `+${earned}`,
                    alpha: 1,
                    vy: -1.5
                });

                // Spawn block blast particles
                connected.forEach(cell => {
                    const block = grid[cell.r][cell.c];
                    const px = OFFSET_X + cell.c * CELL_SIZE + CELL_SIZE / 2;
                    const py = OFFSET_Y + cell.r * CELL_SIZE + CELL_SIZE / 2;

                    for (let i = 0; i < 6; i++) {
                        particles.push({
                            x: px,
                            y: py,
                            vx: (Math.random() - 0.5) * 8,
                            vy: (Math.random() - 0.5) * 8,
                            color: block.type.main,
                            size: Math.random() * 6 + 3,
                            life: 1
                        });
                    }
                    grid[cell.r][cell.c] = null;
                });

                // Trigger Laser Beam if combo >= 5 blocks
                if (connected.length >= 5) {
                    lasers.push({ row: row, alpha: 1 });
                    playSound('laser');

                    // Destroy entire row
                    for (let c = 0; c < COLS; c++) {
                        if (grid[row][c]) {
                            grid[row][c] = null;
                        }
                    }
                }

                setTimeout(() => {
                    applyGravityAndRefill();
                }, 200);
            }
        }
    }

    // Physics Gravity Drop & Refill
    function applyGravityAndRefill() {
        for (let c = 0; c < COLS; c++) {
            let emptySlots = 0;
            for (let r = ROWS - 1; r >= 0; r--) {
                if (grid[r][c] === null) {
                    emptySlots++;
                } else if (emptySlots > 0) {
                    const block = grid[r][c];
                    grid[r + emptySlots][c] = block;
                    block.targetYPos = r + emptySlots;
                    grid[r][c] = null;
                }
            }

            // Spawn new blocks at top
            for (let i = 0; i < emptySlots; i++) {
                const targetR = emptySlots - 1 - i;
                const randomType = BLOCK_TYPES[Math.floor(Math.random() * BLOCK_TYPES.length)];
                grid[targetR][c] = {
                    type: randomType,
                    yPos: -1 - i,
                    targetYPos: targetR,
                    scale: 1,
                    opacity: 1
                };
            }
        }

        setTimeout(() => {
            isAnimating = false;
            checkGameEndStatus();
        }, 350);
    }

    // Trigger Rocket Booster Item
    function triggerRocketBooster() {
        if (isAnimating || boosters <= 0) return;
        initAudio();
        boosters--;
        updateUI();
        isAnimating = true;

        const targetCol = Math.floor(Math.random() * COLS);
        const rx = OFFSET_X + targetCol * CELL_SIZE + CELL_SIZE / 2;
        flyingRockets.push({ x: rx, y: OFFSET_Y + ROWS * CELL_SIZE, vy: -14, col: targetCol });
        playSound('rocket');

        // Destroy column blocks
        for (let r = 0; r < ROWS; r++) {
            if (grid[r][targetCol]) {
                const px = OFFSET_X + targetCol * CELL_SIZE + CELL_SIZE / 2;
                const py = OFFSET_Y + r * CELL_SIZE + CELL_SIZE / 2;
                for (let i = 0; i < 5; i++) {
                    particles.push({
                        x: px,
                        y: py,
                        vx: (Math.random() - 0.5) * 6,
                        vy: (Math.random() - 0.5) * 6,
                        color: grid[r][targetCol].type.main,
                        size: Math.random() * 6 + 2,
                        life: 1
                    });
                }
                grid[r][targetCol] = null;
            }
        }

        setTimeout(() => {
            applyGravityAndRefill();
        }, 400);
    }

    // Check Win/Game Over
    function checkGameEndStatus() {
        if (moves <= 0) {
            playSound('win');
            modalTitle.textContent = 'MÀN CHƠI HOÀN THÀNH!';
            modalMessage.textContent = 'Bạn đã ghi được điểm số ấn tượng!';
            finalScore.textContent = score.toString();
            earnedCoins.textContent = '+50 🪙';
            coins += 50;
            updateUI();
            gameModal.classList.remove('hidden');
        }
    }

    // Event Listeners
    window.addEventListener('resize', resizeCanvas);
    canvas.addEventListener('click', handleTap);
    canvas.addEventListener('touchstart', handleTap, { passive: true });

    btnRocketBooster.addEventListener('click', triggerRocketBooster);

    btnRestart.addEventListener('click', () => {
        score = 192;
        moves = 13;
        boosters = 4;
        initGame();
    });

    btnClose.addEventListener('click', () => {
        alert('Cảm ơn bạn đã chơi Block Blast Rocket!');
    });

    btnNextRound.addEventListener('click', () => {
        round++;
        moves = 13;
        gameModal.classList.add('hidden');
        initGame();
    });

    // Start Engine
    resizeCanvas();
    initGame();
    requestAnimationFrame(render);
})();
