/*
 * /Games/Play page script
 * - Robust PRG animation: stores previous board in sessionStorage, compares on load, animates only the newly placed disc.
 * - Win highlighting: if finished and a win line can be derived from board state, marks the winning cells.
 *
 * No dependency on BLL/DAL; purely DOM-driven.
 */
(() => {
    const boardEl = document.querySelector("[data-cx-board]");
    if (!boardEl) return;

    const cols = parseInt(boardEl.getAttribute("data-cols") || "0", 10);
    const rows = parseInt(boardEl.getAttribute("data-rows") || "0", 10);
    const status = (boardEl.getAttribute("data-status") || "").toLowerCase(); // "inprogress" / "finished"
    const wrap = (boardEl.getAttribute("data-wrap") || "false").toLowerCase() === "true";
    const connect = parseInt(boardEl.getAttribute("data-connect") || "0", 10);

    const key = "cx:board:" + (boardEl.getAttribute("data-gameid") || "unknown");

    const current = readBoardFromDom(boardEl, rows, cols);
    const previous = readBoardFromStorage(key, rows, cols);

    // Store current snapshot for the next navigation (PRG reload).
    try {
        sessionStorage.setItem(key, JSON.stringify(current));
    } catch {
        // ignore storage errors
    }

    // Animate last move:
    // - If exactly one cell changed empty->piece, animate that.
    // - If multiple placements happened in one PRG (e.g., human + AI), animate the latest placement only.
    const delta = findLastPlacementDelta(previous, current);
    if (delta) {
        animateDrop(boardEl, delta, rows);
    }

    // Win highlight: only try when finished and board is small-ish and connect is provided.
    // Safe fallback: status panel highlight is handled by CSS class on body if provided by Razor.
    if (status === "finished" && cols > 0 && rows > 0 && connect >= 3) {
        const winLine = deriveWinLine(current, cols, rows, connect, wrap);
        if (winLine && winLine.length > 0) {
            boardEl.classList.add("cx-win");
            for (const p of winLine) {
                const cell = boardEl.querySelector(`[data-x="${p.x}"][data-y="${p.y}"]`);
                if (cell) cell.setAttribute("data-win", "1");
            }
        }
    }

    function readBoardFromDom(root, height, width) {
        const grid = [];
        for (let y = 0; y < height; y++) {
            const row = [];
            for (let x = 0; x < width; x++) {
                const cell = root.querySelector(`[data-x="${x}"][data-y="${y}"]`);
                const v = cell ? parseInt(cell.getAttribute("data-v") || "0", 10) : 0;
                row.push(Number.isFinite(v) ? v : 0);
            }
            grid.push(row);
        }
        return grid;
    }

    function readBoardFromStorage(storageKey, height, width) {
        try {
            const raw = sessionStorage.getItem(storageKey);
            if (!raw) return null;
            const parsed = JSON.parse(raw);
            if (!Array.isArray(parsed) || parsed.length !== height) return null;
            for (let y = 0; y < height; y++) {
                if (!Array.isArray(parsed[y]) || parsed[y].length !== width) return null;
            }
            return parsed;
        } catch {
            return null;
        }
    }

    function findLastPlacementDelta(prev, cur) {
        if (!prev) return null;

        const placements = [];

        for (let y = 0; y < rows; y++) {
            for (let x = 0; x < cols; x++) {
                const a = prev[y][x] || 0;
                const b = cur[y][x] || 0;

                if (a === b) continue;

                // Only consider empty -> piece placements; ignore anything else to avoid wrong animations.
                if (a === 0 && (b === 1 || b === 2)) {
                    placements.push({ x, y, v: b });
                } else {
                    return null;
                }
            }
        }

        if (placements.length === 0) return null;

        // Heuristic: latest placed disc is typically the one that lands lowest (largest y).
        // If tie, keep first (stable).
        placements.sort((p1, p2) => p2.y - p1.y);

        return placements[0];
    }

    function animateDrop(root, delta, height) {
        const { x, y } = delta;

        const cell = root.querySelector(`[data-x="${x}"][data-y="${y}"]`);
        if (!cell) return;

        const disc = cell.querySelector(".cx-disc");
        if (!disc) return;

        // Compute a "from Y" distance roughly based on how far it would drop from above the board.
        // Using cell size + gaps: estimate = (height - 1 - y + 1.5) * cellSize
        const rect = cell.getBoundingClientRect();
        const cellSize = Math.min(rect.width, rect.height) || 48;
        const fromCells = (height - 1 - y) + 1.5;
        const fromY = -Math.round(fromCells * cellSize);

        disc.style.setProperty("--fromY", fromY + "px");
        disc.classList.add("cx-piece--animating");

        // Remove class after animation so it won't keep re-animating on reflow.
        setTimeout(() => disc.classList.remove("cx-piece--animating"), 700);
    }

    function deriveWinLine(board, width, height, need, isWrap) {
        // Directions: right, up, diag up-right, diag up-left
        const dirs = [
            { dx: 1, dy: 0 },
            { dx: 0, dy: 1 },
            { dx: 1, dy: 1 },
            { dx: -1, dy: 1 }
        ];

        const inBounds = (x, y) => x >= 0 && x < width && y >= 0 && y < height;

        const at = (x, y) => {
            if (isWrap) {
                const wx = ((x % width) + width) % width;
                const wy = ((y % height) + height) % height;
                return board[wy][wx];
            }
            if (!inBounds(x, y)) return 0;
            return board[y][x];
        };

        // Brute force start points
        for (let y = 0; y < height; y++) {
            for (let x = 0; x < width; x++) {
                const v = at(x, y);
                if (v !== 1 && v !== 2) continue;

                for (const d of dirs) {
                    const line = [{ x, y }];
                    let ok = true;

                    for (let k = 1; k < need; k++) {
                        const nx = x + d.dx * k;
                        const ny = y + d.dy * k;
                        if (at(nx, ny) !== v) {
                            ok = false;
                            break;
                        }
                        // Map wrapped coords to canonical grid coordinates for DOM selection
                        const cx = isWrap ? ((nx % width) + width) % width : nx;
                        const cy = isWrap ? ((ny % height) + height) % height : ny;
                        line.push({ x: cx, y: cy });
                    }

                    if (ok) return line;
                }
            }
        }

        return null;
    }
})();