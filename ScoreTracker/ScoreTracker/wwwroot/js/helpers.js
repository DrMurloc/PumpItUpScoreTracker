export async function refreshLogin() {
    await fetch("/Logout/Refresh");
}


export async function downloadFileFromStream(fileName, contentStreamReference) {
    const arrayBuffer = await contentStreamReference.arrayBuffer();
    const blob = new Blob([arrayBuffer]);
    const url = URL.createObjectURL(blob);

    triggerFileDownload(fileName, url);

    URL.revokeObjectURL(url);
}

export function setThemeClass(className) {
    document.body.classList.remove('theme-xx', 'theme-phoenix', 'theme-phoenix2');
    document.body.classList.add(className);
}

export function triggerFileDownload(fileName, url) {
    const anchorElement = document.createElement('a');
    anchorElement.href = url;
    anchorElement.download = fileName ?? '';
    anchorElement.click();
    anchorElement.remove();
}

export function scrollRail(element, direction) {
    if (!element) return;
    element.scrollBy({ left: direction * element.clientWidth * 0.8, behavior: 'smooth' });
}

export function scrollToStart(element) {
    if (element) element.scrollIntoView();
}
