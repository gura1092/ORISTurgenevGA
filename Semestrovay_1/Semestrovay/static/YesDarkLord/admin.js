// AJAX-сохранение изменений карточки без перезагрузки страницы.
document.addEventListener("submit", async (event) => {
    const form = event.target.closest('form[data-ajax-form="card-edit"]');
    if (!form) return;

    event.preventDefault();
    if (form.dataset.submitting === "true") return;

    const button = form.querySelector('button[type="submit"]');
    const feedback = form.querySelector(".ajax-feedback");
    const originalButtonText = button ? button.textContent : "";
    form.dataset.submitting = "true";
    if (button) {
        button.disabled = true;
        button.textContent = "Сохранение...";
    }
    if (feedback) {
        feedback.textContent = "";
        feedback.className = "ajax-feedback";
    }

    try {
        // RequestParameterBinder ожидает обычную urlencoded-форму.
        const values = new URLSearchParams();
        for (const [key, value] of new FormData(form).entries()) {
            values.append(key, String(value));
        }

        const response = await fetch(form.action, {
            method: "POST",
            credentials: "same-origin",
            headers: {
                "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8",
                "X-Requested-With": "XMLHttpRequest",
                "Accept": "application/json"
            },
            body: values.toString()
        });

        let result;
        try {
            result = await response.json();
        } catch {
            throw new Error("Сервер вернул неожиданный ответ. Проверьте авторизацию и журнал сервера.");
        }

        if (!response.ok || !result.success) {
            throw new Error(result.message || `Не удалось сохранить изменения (HTTP ${response.status}).`);
        }

        if (feedback) {
            feedback.textContent = result.message || "Изменения сохранены.";
            feedback.classList.add("is-success");
        }
    } catch (error) {
        if (feedback) {
            feedback.textContent = error.message || "Не удалось сохранить изменения.";
            feedback.classList.add("is-error");
        } else {
            window.alert(error.message || "Не удалось сохранить изменения.");
        }
    } finally {
        form.dataset.submitting = "false";
        if (button) {
            button.disabled = false;
            button.textContent = originalButtonText;
        }
    }
});

// Подтверждение перед удалением данных в административной панели.
document.addEventListener("submit", (event) => {
    const form = event.target.closest("form[data-confirm]");
    if (!form) return;

    const message = form.dataset.confirm || "Подтвердить действие?";
    if (!window.confirm(message)) {
        event.preventDefault();
    }
});
