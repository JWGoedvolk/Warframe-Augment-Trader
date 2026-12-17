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
        await response.json();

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
    } catch (error) {
        searchStatus.textContent = error.message;
    } finally {
        submitButton.disabled = false;
    }
});
//#endregion