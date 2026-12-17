//#region Data Displaying

const resultContainer = document.querySelector("#search-results");
const activeCharts = [];

function RenderOrderCharts(items) {
    // Clears out any currently displaying charts
    for (const chart of activeCharts) {
        chart.destroy();
    }
    activeCharts.length = 0;
    resultContainer.replaceChildren();

    for (const result of items) {
        // Create the section that will hold the item's data displays
        const itemSection = document.createElement("section");
        itemSection.className = "result-item";

        // Give the section a heading for the item's data it will be displaying
        const heading = document.createElement("h2");
        heading.textContent = result.orderedItem?.name ?? "Item";
        itemSection.append(heading);

        // Create the 2 charts for selling and buying
        const chartPair = document.createElement("div");
        chartPair.className = "chart-pair";
        createOrderChart(result.sell, "Sell Orders", chartPair);
        createOrderChart(result.buy, "Buy Orders", chartPair);
        itemSection.append(chartPair);

        // Add the item's data displays to the rest of the item data displays
        resultContainer.append(itemSection);
    }

    resultContainer.hidden = items.length === 0; // Automatically hide the result section if there is nothing to display
}

function createOrderChart(orders, title, parent) {
    const panel = document.createElement("section");
    panel.className = "chart-panel";
    const heading = document.createElement("h3");
    heading.textContent = title;
    panel.append(heading);

    if (!orders?.length) {
        const message = document.createElement("p");
        message.textContent = "No order given";
        panel.append(message);
        parent.append(panel);
        return;
    }

    const prices = orders.map(order => Number(order.platinum));
    const average = prices.reduce((total, price) => total + price, 0) / prices.length;

    const summary = document.createElement("p");
    summary.textContent = `${prices.length} orders | average: ${average.toFixed(2)} platinum`;
    panel.append(summary);

    const canvasContainer = document.createElement("div");
    canvasContainer.className = "chart-canvas";
    const canvas = document.createElement("canvas");
    canvasContainer.append(canvas);
    panel.append(canvasContainer);
    parent.append(panel);

    const chart = new Chart(canvas, {
        type: "bar",
        data: {
            labels: prices.map((_, index) => `Order ${index + 1}`),
            datasets: [
                {
                    type: "bar",
                    label: "Order Price",
                    data: prices,
                    backgroundColor: title === "Sell orders"
                        ? "rgba(224, 95, 75, 0.7)"
                        : "rgba(74, 144, 226, 0.7)"
                },
                {
                    type: "line",
                    label: `Average: ${average.toFixed(2)}p`,
                    data: prices.map(() => average),
                    borderColor: "#f0b429",
                    borderDash: [6, 4],
                    pointRadius: 0,
                    borderWidth: 2
                }
            ]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            scales: {
                y: {
                    beginAtZero: true,
                    title: {
                        display: true,
                        text: "Price (platinum)"
                    }
                },
                x: {
                    title: {
                        display: true,
                        text: "Order position"
                    }
                }
            }
        }
    })

    activeCharts.push(chart);
}

//#endregion

//#region Quick Search
const itemInput = document.querySelector('#item-search');
const suggestionsList = document.querySelector('#item-suggestions');
const quickSearchForm = document.querySelector('#quick-search-form');
const searchStatus = document.querySelector('#search-status');
const suggestionsByName = new Map();
let suggestionTimer;

itemInput.addEventListener('input', () => {
    // Debounce requests so we wait briefly for the user to stop typing.
    clearTimeout(suggestionTimer);

    const query = itemInput.value.trim();
    if (query.length < 2) {
        suggestionsList.replaceChildren();
        suggestionsByName.clear();
        return;
    }
    suggestionTimer = setTimeout(() => { loadSuggestions(query); }, 250);
});

async function loadSuggestions(query) {
    try {
        const response = await fetch(`api/items?query=${encodeURIComponent(query)}`);
        if (!response.ok) {
            throw new Error("Could not load item suggestions");
        }
        const items = await response.json();
        suggestionsList.replaceChildren();
        suggestionsByName.clear();
        for (const item of items) {
            const option = document.createElement('option');
            option.value = item.name;
            suggestionsList.appendChild(option);
            suggestionsByName.set(item.name.toLowerCase(), item);
        }
    }
    catch (error) {
        searchStatus.textContent = error.message;
    }
}

quickSearchForm.addEventListener('submit', async (event) => {
    event.preventDefault();

    const selectedName = itemInput.value.trim().toLowerCase();
    const selectedItem = suggestionsByName.get(selectedName);
    if (!selectedItem) {
        searchStatus.textContent = "Choose an item from the list before searching";
        return;
    }

    const submitButton = quickSearchForm.querySelector("button");
    submitButton.disabled = true;
    searchStatus.textContent = `Searching for item ${selectedItem.name}...`;
    try {
        const response = await fetch(
            `/api/items/${encodeURIComponent(selectedItem.slug)}/top-orders`);

        if (!response.ok) {
            throw new Error(`Search failed (HTTP ${response.status}).`);
        }

        // The results are returned by the API; we'll build their display later.
        const result = await response.json();
        RenderOrderCharts([result]);

        searchStatus.textContent =
            `Search completed for ${selectedItem.name}.`;
    } catch (error) {
        searchStatus.textContent = error.message;
    } finally {
        submitButton.disabled = false;
    }
});
//#endregion

//#region Bulk Search
const bulkSearchForm = document.querySelector('#bulk-search-form');
const searchFileInput = document.querySelector('#search-file');

bulkSearchForm.addEventListener('submit', async (event) => {
    event.preventDefault();

    const file = searchFileInput.files[0];
    if (!file) {
        searchStatus.textContent = "Please select a file to upload.";
        return;
    }

    const submitButton = bulkSearchForm.querySelector("button");
    submitButton.disabled = true;
    searchStatus.textContent = `Uploading file ${file.name}...`;

    try {
        const tokenResponse = await fetch('/api/antiforgery');

        if (!tokenResponse.ok) {
            throw new Error("Could not retrieve antiforgery token");
        }

        const { requestToken } = await tokenResponse.json();
        const formData = new FormData();
        formData.append('file', file);
        const response = await fetch('/api/search/bulk', {
            method: "POST",
            headers: {
                "X-CSRF-TOKEN": requestToken
            },
            body: formData
        });

        const outcome = await response.json();

        if (!response.ok) {
            throw new Error(outcome.error ?? "The CSV search failed")
        }

        searchStatus.textContent = `Search completed: ${outcome.itemsMatched} items matched; \n${outcome.unknownNames.length} names were not found.`;
        RenderOrderCharts(outcome.results);
    } catch (error) {
        searchStatus.textContent = error.message;
    } finally {
        submitButton.disabled = false;
    }
});
//#endregion