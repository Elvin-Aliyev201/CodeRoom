document.addEventListener("DOMContentLoaded", function () {

    
    const roleSelects = document.querySelectorAll('.auto-submit-role');
    roleSelects.forEach(select => {
        select.addEventListener('change', function () {
            this.form.submit();
        });
    });

   
    const deleteForms = document.querySelectorAll('.delete-member-form');
    deleteForms.forEach(form => {
        form.addEventListener('submit', function (e) {
            const username = this.getAttribute('data-username');
            const isConfirmed = confirm(`⚠️ "${username}" adlı istifadəçini layihədən silmək istədiyinizə əminsiniz?`);

            if (!isConfirmed) {
                e.preventDefault(); 
            }
        });
    });

});