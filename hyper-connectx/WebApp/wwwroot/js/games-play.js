/*
 * /Games/Play page script
 * - Robust PRG animation: stores previous board in sessionStorage, compares on load, animates only the newly placed disc.
 * - Win highlighting: if finished and a win line can be derived from board state, marks the winning cells.
 *
 * No dependency on BLL/DAL; purely DOM-driven.
 */
(() => {
    const onReady = (fn) => {
        if (document.readyState === "loading") {
            document.addEventListener("DOMContentLoaded", fn, { once: true });
            return;
        }

        fn();
    };

    onReady(() => {
        const boardEl = document.querySelector("[data-cx-board]");
        if (!boardEl) return;

        const cols = parseInt(boardEl.getAttribute("data-cols") || "0", 10);
        const rows = parseInt(boardEl.getAttribute("data-rows") || "0", 10);
        const status = (boardEl.getAttribute("data-status") || "").toLowerCase(); // "inprogress" / "finished"
        const wrap = (boardEl.getAttribute("data-wrap") || "false").toLowerCase() === "true";
        const connect = parseInt(boardEl.getAttribute("data-connect") || "0", 10);

        // --- Client idempotency ---
    // Cache clientMoveId per user action (click), so:
    // - If the same click causes multiple submits (double-submit, retries, network), the SAME id is reused.
    // - Do NOT regenerate per submit.
    const generateClientMoveId = () => {
        if (window.crypto && typeof window.crypto.randomUUID === "function") {
            return window.crypto.randomUUID();
        }

        // Fallback GUID v4-ish; sufficient as client-generated idempotency key.
        const s4 = () => Math.floor((1 + Math.random()) * 0x10000).toString(16).substring(1);
        return `${s4()}${s4()}-${s4()}-${s4()}-${s4()}-${s4()}${s4()}${s4()}`;
    };

    // Store idempotency ids in-memory per page instance (tab).
    // Keyed by "action signature" so a single user click reuses same id if multiple submit events fire.
    const moveIdCache = new Map();

    const getActionSignature = (formEl) => {
        // This is safe even if some are missing; it still prevents regenerating on the same action.
        const gid = (formEl.querySelector('input[name="gameId"]') || {}).value || "";
        const handler = formEl.getAttribute("data-handler") || formEl.getAttribute("asp-page-handler") || "";
        const column = (formEl.querySelector('input[name="column"]') || {}).value || "";
        const expectedMoveNumber = (formEl.querySelector('input[name="expectedMoveNumber"]') || {}).value || "";
        return `${gid}|${handler}|${column}|${expectedMoveNumber}`;
    };

    const ensureClientMoveIdForForm = (formEl) => {
        const input = formEl.querySelector('input[name="clientMoveId"]');
        if (!input) return;

        const existing = String(input.value || "").trim();
        if (existing.length > 0) return;

        const sig = getActionSignature(formEl);
        const cached = moveIdCache.get(sig);
        if (cached) {
            input.value = cached;
            return;
        }

        const id = generateClientMoveId();
        moveIdCache.set(sig, id);
        input.value = id;
    };

    // IMPORTANT: Use capture + non-passive so we can synchronously set hidden input before the request is built.
    document.querySelectorAll("form[data-cx-moveform]").forEach((formEl) => {
        formEl.addEventListener("submit", (e) => ensureClientMoveIdForForm(formEl), { capture: true });
    });

    // Also ensure on click (primary path) so we cache-per-click earlier than submit.
    document.querySelectorAll('form[data-cx-moveform] button[type="submit"], form[data-cx-moveform] input[type="submit"]').forEach((btn) => {
        btn.addEventListener("click", (e) => {
            const formEl = btn.closest("form");
            if (formEl) ensureClientMoveIdForForm(formEl);
        }, { capture: true });
    });

    // --- Live updates (active polling) ---
    // RemoteLink only:
    // - Poll regardless of whose turn it is
    // - Baseline is initialized from the first /Games/State response (NOT from Razor-rendered DOM attributes),
    //   because the server-rendered moveNumber can already be up-to-date and would prevent detecting changes.
    // - Track lastSeenMove purely in JS.
    // - Reload only when state.moveNumber !== lastSeenMove.
    //
    // Local games must NOT poll.
    const isRemoteLink = (boardEl.getAttribute("data-remote") || "").toLowerCase() === "true";

    // Mutable, per-tab baseline. MUST start as null and be set from the first /Games/State response.
    let lastSeenMove = null;

    if (isRemoteLink) {
        const gid = (boardEl.getAttribute("data-gameid") || "").trim();
        if (gid.length > 0) {
            const pollIntervalMs = 1500;
            let stopped = false;

            const getPollToken = () => {
                // Primary: query string (share link)
                const url = new URL(window.location.href);
                const fromUrl = (url.searchParams.get("t") || "").trim();
                if (fromUrl.length > 0) return fromUrl;

                // Fallback: data attribute (useful for cases where URL was altered by navigation)
                return (boardEl.getAttribute("data-polltoken") || "").trim();
            };

            // TEMP diagnostics: enabled in Development only
            const isDev = (document.documentElement.getAttribute("data-env") || "").toLowerCase() === "development";
            const log = (...args) => { if (isDev) console.log(...args); };

            let didLogFetchError = false;

            const tick = async () => {
                if (stopped) return;

                let httpStatus = null;
                let returnedMoveNumber = null;

                try {
                    const t = getPollToken();

                    // If token is absent, skip fetch, but keep ticking (token may appear after redirect/PRG).
                    if (t.length === 0) return;

                    const pollUrl = `/Games/State/${encodeURIComponent(gid)}?t=${encodeURIComponent(t)}&_ts=${Date.now()}`;

                    const res = await fetch(pollUrl, {
                        method: "GET",
                        headers: { "Accept": "application/json" },
                        cache: "no-store"
                    });

                    httpStatus = res.status;

                    if (!res.ok) {
                        // Log response body once for easier diagnosis
                        if (!didLogFetchError) {
                            didLogFetchError = true;
                            let bodyText = "";
                            try { bodyText = await res.text(); } catch { /* ignore */ }
                            log("[cx][poll][fetch-failed]", { gameId: gid, status, httpStatus, responseText: bodyText });
                        }

                        log("[cx][poll][tick]", { gameId: gid, status, httpStatus, returnedMoveNumber, lastSeenMove });
                        return;
                    }

                    const data = await res.json();
                    const stateMoveNumberRaw = data && data.moveNumber != null ? data.moveNumber : null;
                    const stateMoveNumber = parseInt(String(stateMoveNumberRaw ?? ""), 10);
                    if (!Number.isFinite(stateMoveNumber)) {
                        log("[cx][poll][tick]", { gameId: gid, status, httpStatus, returnedMoveNumber, lastSeenMove });
                        return;
                    }

                    returnedMoveNumber = stateMoveNumber;

                    // Initialize baseline from FIRST response.
                    if (lastSeenMove === null) {
                        lastSeenMove = stateMoveNumber;
                        log("[cx][poll][tick]", { gameId: gid, status, httpStatus, returnedMoveNumber, lastSeenMove });
                        return;
                    }

                    if (stateMoveNumber !== lastSeenMove) {
                        log("[cx][poll][reload-triggered]", { gameId: gid, status, httpStatus, returnedMoveNumber, lastSeenMove });
                        // update baseline to avoid reloading loops in case reload is blocked by browser
                        lastSeenMove = stateMoveNumber;
                        window.location.reload();
                        return;
                    }

                    log("[cx][poll][tick]", { gameId: gid, status, httpStatus, returnedMoveNumber, lastSeenMove });
                } catch (err) {
                    if (!didLogFetchError) {
                        didLogFetchError = true;
                        log("[cx][poll][fetch-error]", { gameId: gid, status, httpStatus, returnedMoveNumber, lastSeenMove, error: String(err) });
                    } else {
                        log("[cx][poll][tick]", { gameId: gid, status, httpStatus, returnedMoveNumber, lastSeenMove });
                    }
                }
            };

            // Start immediately, then repeat.
            tick();

            const handle = setInterval(tick, pollIntervalMs);
            window.addEventListener("beforeunload", () => {
                stopped = true;
                clearInterval(handle);
            });
        }
    }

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
    });
})();