(function () {
  "use strict";

  const DIALOG_ID = "ax-confirm-dialog";
  const ALLOWED_VARIANTS = new Set(["primary", "danger", "secondary"]);

  let activeState = null;

  function ensureDialog() {
    let dialog = document.getElementById(DIALOG_ID);
    if (!dialog) {
      dialog = document.createElement("dialog");
      dialog.id = DIALOG_ID;
      dialog.className = "ax-dialog";
      dialog.setAttribute("aria-modal", "true");
      document.body.appendChild(dialog);
    }

    if (!dialog.querySelector("[data-ax-dialog-confirm]")) {
      dialog.textContent = "";

      const header = document.createElement("div");
      header.className = "ax-dialog__header";

      const title = document.createElement("h3");
      title.id = "ax-confirm-dialog-title";
      title.className = "ax-dialog__title";
      title.setAttribute("data-ax-dialog-title", "");

      const closeBtn = document.createElement("button");
      closeBtn.type = "button";
      closeBtn.className = "ax-dialog__close";
      closeBtn.setAttribute("aria-label", "關閉");
      closeBtn.setAttribute("data-ax-dialog-cancel", "");
      closeBtn.textContent = "×";

      header.appendChild(title);
      header.appendChild(closeBtn);

      const body = document.createElement("div");
      body.className = "ax-dialog__body";

      const message = document.createElement("p");
      message.id = "ax-confirm-dialog-message";
      message.setAttribute("data-ax-dialog-message", "");

      const summary = document.createElement("div");
      summary.className = "ax-dialog__summary";
      summary.setAttribute("data-ax-dialog-summary", "");
      summary.hidden = true;

      body.appendChild(message);
      body.appendChild(summary);

      const footer = document.createElement("div");
      footer.className = "ax-dialog__footer";

      const cancelBtn = document.createElement("button");
      cancelBtn.type = "button";
      cancelBtn.className = "ax-btn ax-btn--secondary";
      cancelBtn.setAttribute("data-ax-dialog-cancel", "");
      cancelBtn.textContent = "取消";

      const confirmBtn = document.createElement("button");
      confirmBtn.type = "button";
      confirmBtn.className = "ax-btn ax-btn--primary";
      confirmBtn.setAttribute("data-ax-dialog-confirm", "");
      confirmBtn.textContent = "確認";

      footer.appendChild(cancelBtn);
      footer.appendChild(confirmBtn);

      dialog.appendChild(header);
      dialog.appendChild(body);
      dialog.appendChild(footer);
    }

    const titleEl = dialog.querySelector("[data-ax-dialog-title]");
    const msgEl = dialog.querySelector("[data-ax-dialog-message]");
    if (titleEl && titleEl.id) {
      dialog.setAttribute("aria-labelledby", titleEl.id);
    }
    if (msgEl && msgEl.id) {
      dialog.setAttribute("aria-describedby", msgEl.id);
    }

    if (!dialog.dataset.axInitialized) {
      bindDialogEvents(dialog);
      dialog.dataset.axInitialized = "true";
    }

    return dialog;
  }

  function bindDialogEvents(dialog) {
    dialog.addEventListener("click", function (event) {
      if (event.target.closest("[data-ax-dialog-confirm]")) {
        finishDialog(dialog, true);
        return;
      }

      if (event.target.closest("[data-ax-dialog-cancel]")) {
        finishDialog(dialog, false);
        return;
      }

      if (event.target === dialog) {
        const rect = dialog.getBoundingClientRect();
        const isOutside =
          event.clientX < rect.left ||
          event.clientX > rect.right ||
          event.clientY < rect.top ||
          event.clientY > rect.bottom;
        if (isOutside) {
          finishDialog(dialog, false);
        }
      }
    });

    dialog.addEventListener("cancel", function (event) {
      event.preventDefault();
      finishDialog(dialog, false);
    });
  }

  function finishDialog(dialog, confirmed) {
    if (!activeState) {
      if (dialog.open) {
        dialog.close();
      }
      return;
    }

    const state = activeState;
    activeState = null;

    if (dialog.open) {
      dialog.close(confirmed ? "confirm" : "cancel");
    }

    if (!confirmed && state.triggerEl && typeof state.triggerEl.focus === "function") {
      state.triggerEl.focus();
    }

    state.resolve(confirmed);
  }

  function readElementSummary(el) {
    if (!el) {
      return "";
    }

    let value = "";
    if (el.dataset && el.dataset.axSummaryText) {
      value = el.dataset.axSummaryText.trim();
    } else if (el.tagName === "SELECT") {
      const opt = el.options[el.selectedIndex];
      value = opt ? opt.textContent.trim() : "";
    } else if ("value" in el && typeof el.value === "string" && el.tagName === "INPUT") {
      value = el.value.trim();
    } else {
      value = (el.textContent || "").trim();
    }

    if (!value) {
      return "";
    }

    const label = el.dataset && el.dataset.axSummaryLabel ? el.dataset.axSummaryLabel.trim() : "";
    return label ? `${label}：${value}` : value;
  }

  function buildConfirmOptions(sourceEl, form) {
    const title = sourceEl.getAttribute("data-ax-confirm-title") || "確認操作";
    let message = sourceEl.getAttribute("data-ax-confirm-message") || "確定要執行此操作嗎？";
    const confirmLabel = sourceEl.getAttribute("data-ax-confirm-label") || "確認";
    const cancelLabel = sourceEl.getAttribute("data-ax-confirm-cancel-label") || "取消";
    const rawVariant = (sourceEl.getAttribute("data-ax-confirm-variant") || "primary").toLowerCase();
    const variant = ALLOWED_VARIANTS.has(rawVariant) ? rawVariant : "primary";

    const summaryLines = [];

    const selectSelector = sourceEl.getAttribute("data-ax-confirm-select");
    if (selectSelector) {
      const selectEl = form.querySelector(selectSelector) || document.querySelector(selectSelector);
      if (selectEl && selectEl.tagName === "SELECT") {
        const opt = selectEl.options[selectEl.selectedIndex];
        const selectedText = opt ? opt.textContent.trim() : "";
        if (message.includes("{value}") || message.includes("{selected}")) {
          message = message
            .replaceAll("{value}", selectedText)
            .replaceAll("{selected}", selectedText);
        } else if (selectedText) {
          summaryLines.push(selectedText);
        }
      }
    }

    const summarySelector = sourceEl.getAttribute("data-ax-confirm-summary");
    if (summarySelector) {
      const selectors = summarySelector
        .split(",")
        .map(function (s) {
          return s.trim();
        })
        .filter(Boolean);

      for (const selector of selectors) {
        const target = form.querySelector(selector) || document.querySelector(selector);
        const line = readElementSummary(target);
        if (line) {
          summaryLines.push(line);
        }
      }
    }

    return {
      title: title,
      message: message,
      summary: summaryLines.join("\n"),
      confirmLabel: confirmLabel,
      cancelLabel: cancelLabel,
      variant: variant
    };
  }

  function openConfirmDialog(options, triggerEl) {
    const dialog = ensureDialog();

    if (typeof dialog.showModal !== "function") {
      const fallbackText = options.summary
        ? `${options.message}\n\n${options.summary}`
        : options.message;
      return Promise.resolve(window.confirm(fallbackText));
    }

    const titleEl = dialog.querySelector("[data-ax-dialog-title]");
    const messageEl = dialog.querySelector("[data-ax-dialog-message]");
    const summaryEl = dialog.querySelector("[data-ax-dialog-summary]");
    const confirmBtn = dialog.querySelector("[data-ax-dialog-confirm]");
    const cancelBtns = dialog.querySelectorAll("button[data-ax-dialog-cancel]");

    if (titleEl) {
      titleEl.textContent = options.title || "確認操作";
    }
    if (messageEl) {
      messageEl.textContent = options.message || "";
    }
    if (summaryEl) {
      if (options.summary) {
        summaryEl.textContent = options.summary;
        summaryEl.hidden = false;
      } else {
        summaryEl.textContent = "";
        summaryEl.hidden = true;
      }
    }
    if (confirmBtn) {
      confirmBtn.textContent = options.confirmLabel || "確認";
      confirmBtn.className = `ax-btn ax-btn--${options.variant || "primary"}`;
    }

    const footerCancelBtn = dialog.querySelector(".ax-dialog__footer [data-ax-dialog-cancel]");
    if (footerCancelBtn) {
      footerCancelBtn.textContent = options.cancelLabel || "取消";
    } else if (cancelBtns.length > 0) {
      cancelBtns[cancelBtns.length - 1].textContent = options.cancelLabel || "取消";
    }

    return new Promise(function (resolve) {
      activeState = {
        resolve: resolve,
        triggerEl: triggerEl || document.activeElement
      };

      if (dialog.open) {
        dialog.close();
      }
      dialog.showModal();
    });
  }

  function hasConfirmConfig(el) {
    return Boolean(
      el &&
        (el.hasAttribute("data-ax-confirm-title") ||
          el.hasAttribute("data-ax-confirm-message"))
    );
  }

  document.addEventListener("submit", function (event) {
    const form = event.target;
    if (!(form instanceof HTMLFormElement)) {
      return;
    }

    if (form.dataset.axConfirmed === "true") {
      delete form.dataset.axConfirmed;
      return;
    }

    const submitter = event.submitter || null;
    const sourceEl = hasConfirmConfig(submitter)
      ? submitter
      : hasConfirmConfig(form)
        ? form
        : null;

    if (!sourceEl) {
      return;
    }

    event.preventDefault();

    if (typeof form.reportValidity === "function" && !form.reportValidity()) {
      return;
    }

    const options = buildConfirmOptions(sourceEl, form);
    const triggerEl = submitter || document.activeElement;

    openConfirmDialog(options, triggerEl).then(function (confirmed) {
      if (!confirmed) {
        return;
      }

      form.dataset.axConfirmed = "true";
      if (typeof form.requestSubmit === "function") {
        form.requestSubmit(submitter || undefined);
      } else {
        form.submit();
      }
    });
  });

  window.AxDialog = {
    confirm: function (options) {
      return openConfirmDialog(options || {}, document.activeElement);
    }
  };
})();
