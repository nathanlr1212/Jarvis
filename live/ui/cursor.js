const p = new URLSearchParams(location.search)
document.querySelector('#spot').className = p.get('shape')
document.querySelector('b').textContent = p.get('number')
