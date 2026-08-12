// Thin Quill bridge for the CMS rich-text editor.
// Keeps content synced by writing innerHTML into a hidden <input> and dispatching
// an 'input' event — Blazor's native event binding reads it, so no DotNet interop
// is required. Server-side HtmlSanitizer is the real XSS boundary on save.

window.islamCopilotQuill = (() => {
    const CDN_CSS = 'https://cdnjs.cloudflare.com/ajax/libs/quill/2.0.2/quill.snow.css';
    const CDN_JS = 'https://cdnjs.cloudflare.com/ajax/libs/quill/2.0.2/quill.min.js';

    let loaded = false;

    async function ensureQuill() {
        if (window.Quill) return true;
        if (!document.querySelector('link[data-quill-css]')) {
            const link = document.createElement('link');
            link.rel = 'stylesheet';
            link.href = CDN_CSS;
            link.dataset.quillCss = '1';
            document.head.appendChild(link);
        }
        return new Promise((resolve) => {
            if (window.Quill) return resolve(true);
            const script = document.createElement('script');
            script.src = CDN_JS;
            script.onload = () => { loaded = true; resolve(true); };
            script.onerror = () => resolve(false);
            document.head.appendChild(script);
        });
    }

    async function init(containerId, initialHtml) {
        await ensureQuill();
        const el = document.getElementById(containerId);
        if (!el || !window.Quill) return;

        const editor = new Quill(el, {
            theme: 'snow',
            placeholder: 'Write content here...',
            modules: {
                toolbar: [
                    [{ header: [2, 3, false] }],
                    ['bold', 'italic', 'underline'],
                    [{ list: 'ordered' }, { list: 'bullet' }],
                    [{ align: [] }],
                    ['link'],
                    ['blockquote'],
                    ['clean']
                ]
            }
        });

        if (initialHtml) editor.root.innerHTML = initialHtml;
        editor.dataBlazor = containerId;

        const hidden = document.getElementById(containerId + '_h');
        editor.on('text-change', () => {
            if (!hidden) return;
            hidden.value = editor.root.innerHTML;
            hidden.dispatchEvent(new Event('input', { bubbles: true }));
        });
        if (hidden) {
            hidden.value = editor.root.innerHTML;
            hidden.dispatchEvent(new Event('input', { bubbles: true }));
        }
    }

    async function setHtml(containerId, html) {
        await ensureQuill();
        // Re-init if not present; Quill stores nothing globally, so we look for the
        // .ql-editor child to detect an existing instance.
        const editorRoot = document.querySelector(`#${containerId} .ql-editor`);
        if (editorRoot) editorRoot.innerHTML = html || '';
    }

    return { ensureQuill, init, setHtml };
})();