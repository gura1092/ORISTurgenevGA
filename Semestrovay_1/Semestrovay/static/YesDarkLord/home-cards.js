// Загружает карточки для главной страницы непосредственно из PostgreSQL через контроллер.
document.addEventListener("DOMContentLoaded", async () => {
    const container = document.getElementById("home-preview-cards");
    if (!container) return;

    const showMessage = (message) => {
        container.replaceChildren();
        const paragraph = document.createElement("p");
        paragraph.className = "home-cards-status";
        paragraph.textContent = message;
        container.appendChild(paragraph);
    };

    try {
        const response = await fetch("/Wiki/HomePreview", {
            method: "GET",
            credentials: "same-origin",
            cache: "no-store",
            headers: { "Accept": "application/json" }
        });

        const result = await response.json();
        if (!response.ok || !result.success || !Array.isArray(result.cards)) {
            showMessage(result.message || "Не удалось загрузить карточки из базы данных.");
            return;
        }

        if (result.cards.length === 0) {
            showMessage("В базе данных пока нет карточек.");
            return;
        }

        container.replaceChildren();
        result.cards.forEach(card => {
            const link = document.createElement("a");
            link.href = "/Wiki/SearchPage";
            link.className = "preview-card";

            if (card.imagePath) {
                const image = document.createElement("img");
                image.loading = "lazy";
                image.decoding = "async";
                image.src = "/YesDarkLord/" + card.imagePath;
                image.alt = card.name || "Игровая карта";
                link.appendChild(image);
            }

            const name = document.createElement("span");
            name.textContent = card.name || "Без названия";
            link.appendChild(name);

            if (card.type) {
                const type = document.createElement("small");
                type.textContent = card.type;
                link.appendChild(type);
            }

            container.appendChild(link);
        });
    } catch (error) {
        console.error("Ошибка загрузки карточек главной страницы:", error);
        showMessage("Не удалось связаться с сервером. Обновите страницу позже.");
    }
});
