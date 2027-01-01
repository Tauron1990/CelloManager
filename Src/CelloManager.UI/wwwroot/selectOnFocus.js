// Selects the content of marked fields on focus, so that the next digit replaces it; see FieldAttributes.SelectOnFocus.
// It happens here and not in .NET: on the server renderer a late select() takes the focus back from the next field.
let clicked = null;

function isMarked(element) {
    return element instanceof HTMLInputElement && element.hasAttribute('data-select-on-focus');
}

document.addEventListener('focusin', event => {
    if (isMarked(event.target)) event.target.select();
});

// The browser places the caret after the focus event of a click, which removes the selection again.
document.addEventListener('mousedown', event => {
    clicked = isMarked(event.target) && event.target !== document.activeElement ? event.target : null;
});

document.addEventListener('click', event => {
    if (clicked !== null && event.target === clicked && clicked === document.activeElement) clicked.select();
    clicked = null;
});
