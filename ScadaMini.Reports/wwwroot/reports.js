const status = document.querySelector('#status');
const reports = document.querySelector('#reports');
const refresh = document.querySelector('#refresh');
const dateFormat = new Intl.DateTimeFormat('sv-SE', { dateStyle: 'medium', timeStyle: 'medium' });

function renderReport(report) {
    const details = document.createElement('details');
    const summary = document.createElement('summary');
    summary.textContent = `${dateFormat.format(new Date(report.timestamp))} · ${report.passed ? 'Godkänt' : 'Underkänt'}`;
    const table = document.createElement('table');
    const headings = table.createTHead().insertRow();
    for (const name of ['Steg', 'Uppmätt', 'Resultat']) {
        const heading = document.createElement('th');
        heading.scope = 'col';
        heading.textContent = name;
        headings.append(heading);
    }

    const body = table.createTBody();
    for (const step of report.steps) {
        const row = body.insertRow();
        row.insertCell().textContent = step.running ? `${step.requestedSpeed} %` : 'Stopp';
        row.insertCell().textContent = `${step.measuredSpeed} %`;
        row.insertCell().textContent = step.passed ? 'Godkänt' : 'Underkänt';
    }
    details.append(summary, table);
    return details;
}

async function loadReports() {
    refresh.disabled = true;
    status.textContent = 'Hämtar rapporter…';
    try {
        const response = await fetch('/api/reports', { cache: 'no-store' });
        if (!response.ok) throw new Error(response.status);
        const items = await response.json();
        reports.replaceChildren(...items.map(renderReport));
        status.textContent = items.length ? `Antal rapporter: ${items.length}` : 'Inga rapporter har synkats ännu.';
    } catch {
        status.textContent = 'Rapporthistoriken gick inte att hämta.';
    } finally {
        refresh.disabled = false;
    }
}

refresh.addEventListener('click', loadReports);
loadReports();
