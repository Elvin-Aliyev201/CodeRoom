document.addEventListener("DOMContentLoaded", function () {
   
    const loader = document.getElementById('page-loader');
    if (loader) {
        loader.style.opacity = '0';
        setTimeout(() => loader.remove(), 300);
    }

   
    var toastElList = [].slice.call(document.querySelectorAll('.toast'));
    if (toastElList.length > 0 && typeof bootstrap !== 'undefined') {
        var toastList = toastElList.map(function (toastEl) {
            return new bootstrap.Toast(toastEl, { delay: 4000 });
        });
        toastList.forEach(toast => toast.show());
    }
});