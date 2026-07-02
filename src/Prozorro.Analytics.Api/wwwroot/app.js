const currency = new Intl.NumberFormat("uk-UA", {
  style: "currency",
  currency: "UAH",
  maximumFractionDigits: 2
});

const state = {
  loading: false,
  pollTimer: null
};

const els = {
  savings: document.querySelector("#savingsValue"),
  runStatus: document.querySelector("#runStatus"),
  lastUpdated: document.querySelector("#lastUpdated"),
  procurersBody: document.querySelector("#procurersBody"),
  suppliersBody: document.querySelector("#suppliersBody"),
  procurersCount: document.querySelector("#procurersCount"),
  suppliersCount: document.querySelector("#suppliersCount"),
  refreshButton: document.querySelector("#refreshButton"),
  importButton: document.querySelector("#importButton"),
  toast: document.querySelector("#toast")
};

async function fetchJson(url, options) {
  const response = await fetch(url, options);
  if (!response.ok) {
    throw new Error(`${response.status} ${response.statusText}`);
  }

  return response.status === 204 ? null : response.json();
}

function showToast(message, isError = false) {
  els.toast.textContent = message;
  els.toast.className = isError ? "toast error" : "toast";
  els.toast.hidden = false;
  window.clearTimeout(showToast.timer);
  showToast.timer = window.setTimeout(() => {
    els.toast.hidden = true;
  }, 4200);
}

function renderTable(body, countEl, rows) {
  countEl.textContent = rows.length;
  body.innerHTML = "";

  if (!rows.length) {
    const tr = document.createElement("tr");
    tr.innerHTML = `<td class="empty" colspan="2">Дані відсутні</td>`;
    body.appendChild(tr);
    return;
  }

  for (const row of rows) {
    const tr = document.createElement("tr");
    const name = document.createElement("td");
    const amount = document.createElement("td");
    name.textContent = row.name;
    amount.textContent = currency.format(row.contractAmount);
    amount.className = "amount";
    tr.append(name, amount);
    body.appendChild(tr);
  }
}

function renderRun(run) {
  if (!run) {
    els.runStatus.textContent = "Немає запусків";
    return;
  }

  const finished = run.finishedAt ? new Date(run.finishedAt).toLocaleString("uk-UA") : "виконується";
  const error = run.error ? `, помилка: ${run.error}` : "";
  els.runStatus.textContent = `#${run.id}: ${finished}, scanned ${run.scannedCount}, imported ${run.importedCount}${error}`;
}

async function loadDashboard() {
  if (state.loading) {
    return;
  }

  state.loading = true;
  els.refreshButton.disabled = true;

  try {
    const [savings, procurers, suppliers, latestRun] = await Promise.all([
      fetchJson("/api/analytics/savings"),
      fetchJson("/api/analytics/top-procurers?limit=5"),
      fetchJson("/api/analytics/top-suppliers?limit=5"),
      fetchJson("/api/import/runs/latest").catch(error => {
        if (String(error.message).startsWith("404")) {
          return null;
        }

        throw error;
      })
    ]);

    els.savings.textContent = currency.format(savings.totalSavings);
    renderTable(els.procurersBody, els.procurersCount, procurers);
    renderTable(els.suppliersBody, els.suppliersCount, suppliers);
    renderRun(latestRun);
    els.lastUpdated.textContent = `Оновлено ${new Date().toLocaleString("uk-UA")}`;
  } catch (error) {
    showToast(`Не вдалося завантажити dashboard: ${error.message}`, true);
  } finally {
    state.loading = false;
    els.refreshButton.disabled = false;
  }
}

async function pollImport(importRunId) {
  window.clearInterval(state.pollTimer);
  state.pollTimer = window.setInterval(async () => {
    const run = await fetchJson(`/api/import/runs/${importRunId}`);
    renderRun(run);

    if (run.finishedAt) {
      window.clearInterval(state.pollTimer);
      await loadDashboard();
      showToast(run.error ? "Імпорт завершився з помилкою" : "Імпорт завершено");
    }
  }, 2000);
}

async function queueImport() {
  els.importButton.disabled = true;
  try {
    const result = await fetchJson("/api/import/jobs?maxPages=1&maxDetails=50", {
      method: "POST"
    });
    showToast(`Імпорт #${result.importRunId} поставлено в чергу`);
    await pollImport(result.importRunId);
  } catch (error) {
    showToast(`Не вдалося запустити імпорт: ${error.message}`, true);
  } finally {
    els.importButton.disabled = false;
  }
}

els.refreshButton.addEventListener("click", loadDashboard);
els.importButton.addEventListener("click", queueImport);
loadDashboard();
