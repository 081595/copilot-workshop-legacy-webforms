(function () {
  "use strict";

  function initOrderNew() {
    const offerSelect = document.querySelector("[data-offer-select]");
    const productSelect = document.querySelector("[data-product-select]");

    if (!offerSelect || !productSelect) {
      return;
    }

    const errorBox = document.querySelector("[data-offer-error]");
    const fallbackEl = document.querySelector("[data-offer-fallback]");
    let currentController = null;

    function setError(message) {
      if (!errorBox) {
        return;
      }
      if (message) {
        errorBox.textContent = message;
        errorBox.hidden = false;
      } else {
        errorBox.textContent = "";
        errorBox.hidden = true;
      }
    }

    function snapshotOptions(selectEl) {
      return Array.from(selectEl.options).map(function (opt) {
        return {
          value: opt.value,
          text: opt.textContent,
          disabled: opt.disabled,
          selected: opt.selected
        };
      });
    }

    function restoreOptions(selectEl, items) {
      selectEl.textContent = "";
      for (const item of items) {
        const option = document.createElement("option");
        option.value = item.value;
        option.textContent = item.text;
        option.disabled = item.disabled;
        option.selected = item.selected;
        selectEl.appendChild(option);
      }
    }

    function renderProducts(selectEl, products) {
      selectEl.textContent = "";

      if (!Array.isArray(products) || products.length === 0) {
        const emptyOption = document.createElement("option");
        emptyOption.value = "";
        emptyOption.textContent = "此促銷方案無可用產品";
        emptyOption.disabled = true;
        emptyOption.selected = true;
        selectEl.appendChild(emptyOption);
        return;
      }

      for (const item of products) {
        const id = item.productId ?? item.ProductId ?? item.ProductID ?? item.value ?? "";
        const label = item.productText ?? item.ProductText ?? item.text ?? item.name ?? "";
        const option = document.createElement("option");
        option.value = String(id);
        option.textContent = String(label);
        selectEl.appendChild(option);
      }
    }

    function triggerFallbackNavigation(offerId) {
      const fallbackUrl = offerSelect.getAttribute("data-fallback-url");
      if (!fallbackUrl) {
        return false;
      }

      const url = new URL(fallbackUrl, window.location.origin);
      url.searchParams.set("specialOfferId", offerId);

      const customerSelect = document.querySelector("[data-customer-select]");
      if (customerSelect && customerSelect.value) {
        url.searchParams.set("customerId", customerSelect.value);
      }

      const shipMethodSelect = document.querySelector("[data-ship-method-select]");
      if (shipMethodSelect && shipMethodSelect.value) {
        url.searchParams.set("shipMethodId", shipMethodSelect.value);
      }

      window.location.assign(url.toString());
      return true;
    }

    offerSelect.addEventListener("change", function () {
      const offerId = offerSelect.value;
      if (!offerId) {
        return;
      }

      if (currentController) {
        currentController.abort();
      }
      currentController = new AbortController();

      const previousOptions = snapshotOptions(productSelect);
      setError("");

      productSelect.disabled = true;
      productSelect.setAttribute("aria-busy", "true");
      productSelect.textContent = "";

      const loadingOption = document.createElement("option");
      loadingOption.value = "";
      loadingOption.textContent = "載入產品清單中…";
      loadingOption.disabled = true;
      loadingOption.selected = true;
      productSelect.appendChild(loadingOption);

      const baseUrl = offerSelect.getAttribute("data-products-url") || "/OrderNew/Products";
      const requestUrl = new URL(baseUrl, window.location.origin);
      requestUrl.searchParams.set("specialOfferId", offerId);

      fetch(requestUrl.toString(), {
        method: "GET",
        headers: {
          Accept: "application/json",
          "X-Requested-With": "XMLHttpRequest"
        },
        signal: currentController.signal
      })
        .then(function (response) {
          if (!response.ok) {
            throw new Error(`HTTP ${response.status}`);
          }
          return response.json();
        })
        .then(function (data) {
          renderProducts(productSelect, data);
        })
        .catch(function (error) {
          if (error && error.name === "AbortError") {
            return;
          }

          restoreOptions(productSelect, previousOptions);

          if (triggerFallbackNavigation(offerId)) {
            return;
          }

          if (fallbackEl) {
            fallbackEl.hidden = false;
          }
          setError("無法即時載入產品清單，請重試或重新整理方案。");
        })
        .finally(function () {
          productSelect.disabled = false;
          productSelect.removeAttribute("aria-busy");
        });
    });
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", initOrderNew);
  } else {
    initOrderNew();
  }
})();
