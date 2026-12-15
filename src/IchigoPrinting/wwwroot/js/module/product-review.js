
const ratingLabels = [
    "",
    "Rất không hài lòng",
    "Không hài lòng",
    "Bình thường",
    "Hài lòng",
    "Rất hài lòng"
];

function renderStars(form, rating) {
    const ratingInput = form.querySelector("[data-review-rating]");
    const label = form.querySelector("[data-rating-label]");

    form.querySelectorAll(".product-review-star").forEach(button => {
        const value = Number(button.dataset.rating);

        button.classList.toggle("is-active", value <= rating);
        button.setAttribute(
            "aria-pressed",
            value === Number(ratingInput.value) ? "true" : "false"
        );
    });

    label.textContent = ratingLabels[rating] || "Chọn số sao đánh giá";
}

// Hover trên toàn bộ khu vực sao
document.addEventListener("pointerover", function (event) {
    const button = event.target.closest(".product-review-star");
    if (!button) return;

    const form = button.closest("[data-product-review-form]");
    if (!form) return;

    renderStars(form, Number(button.dataset.rating));
});

// Chỉ khôi phục khi con trỏ rời khỏi cả khu vực sao
document.addEventListener("pointerout", function (event) {
    const button = event.target.closest(".product-review-star");
    if (!button) return;

    const form = button.closest("[data-product-review-form]");
    if (!form) return;

    const starGroup = form.querySelector(".product-review-stars__buttons");

    if (starGroup.contains(event.relatedTarget)) return;

    const selectedRating = Number(
        form.querySelector("[data-review-rating]").value
    );

    renderStars(form, selectedRating);
});

// Click để lưu số sao đã chọn
document.addEventListener("click", function (event) {
    const button = event.target.closest(".product-review-star");
    if (!button) return;

    const form = button.closest("[data-product-review-form]");
    if (!form) return;

    const rating = Number(button.dataset.rating);
            
    console.log("ĐÃ CLICK SAO:", rating);

    form.querySelector("[data-review-rating]").value = rating;

    renderStars(form, rating);
});

document.addEventListener("submit", async function (event) {
    const form = event.target.closest("[data-product-review-form]");
    if (!form) return;

    event.preventDefault();

    const button = form.querySelector('button[type="submit"]');
    const message = form.querySelector("[data-review-message]");
    const rating = Number(form.querySelector("[data-review-rating]").value);

    if (rating < 1 || rating > 5) {
        message.textContent = "Vui lòng chọn số sao trước khi gửi.";
        return;
    }

    button.disabled = true;
    message.textContent = "Đang gửi đánh giá...";

    try {
        const response = await fetch(form.action, {
            method: "POST",
            body: new FormData(form)
        });

        const result = await response.json();

        if (response.ok && result.code === "saved") {
            form.innerHTML = '<p class="product-review-done">✓ Đã gửi đánh giá thành công.</p>';
        } else {
            message.textContent = result.message || "Không thể gửi đánh giá.";
            button.disabled = false;
        }
    } catch {
        message.textContent = "Có lỗi kết nối. Vui lòng thử lại.";
        button.disabled = false;
    }
});
