const page = document.body.dataset.page;
document.querySelectorAll(".toc a").forEach((link) => {
  if (link.dataset.page === page) {
    link.classList.add("active");
    link.setAttribute("aria-current", "page");
  } else {
    link.removeAttribute("aria-current");
  }
});
