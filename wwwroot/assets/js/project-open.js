document.addEventListener("DOMContentLoaded", function () {
    const generateBtn = document.getElementById('generateInviteBtn');
    const copyBtn = document.getElementById('copyLinkBtn');

    if (generateBtn) {
        generateBtn.addEventListener('click', async function () {
            const role = document.getElementById('inviteRole').value;

           
            const projectId = this.getAttribute('data-project-id');
            const btn = this;

            btn.disabled = true;
            btn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span> Yaradılır...';

            try {
                const response = await fetch(`/projects/${projectId}/invite`, {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/x-www-form-urlencoded'
                    },
                    body: `role=${role}`
                });

                if (response.ok) {
                    const data = await response.json();
                    document.getElementById('inviteLinkInput').value = data.link;
                    document.getElementById('inviteLinkContainer').classList.remove('d-none');
                    btn.innerText = "Yeni Link Yarat";
                    btn.classList.replace('btn-success', 'btn-outline-success');
                } else {
                    alert("Link yaratmaq mümkün olmadı.");
                    btn.innerText = "Linki Yarat";
                }
            } catch (error) {
                console.error(error);
                alert("Sistem xətası baş verdi.");
                btn.innerText = "Linki Yarat";
            } finally {
                btn.disabled = false;
            }
        });
    }

    if (copyBtn) {
        copyBtn.addEventListener('click', function () {
            const input = document.getElementById('inviteLinkInput');
            input.select();
            document.execCommand('copy');

            const original = this.innerText;
            this.innerText = "Kopyalandı!";
            this.classList.replace('btn-outline-secondary', 'btn-success');

            setTimeout(() => {
                this.innerText = original;
                this.classList.replace('btn-success', 'btn-outline-secondary');
            }, 2000);
        });
    }
});