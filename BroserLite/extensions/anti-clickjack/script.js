(function(){
                    document.addEventListener('click', function(e) {
                        var el = e.target;
                        if (!el || !el.style) return;
                        var st = window.getComputedStyle(el);
                        if ((st.position === 'fixed' || st.position === 'absolute') &&
                            parseInt(st.zIndex || '0', 10) > 9000 &&
                            parseFloat(st.opacity || '1') < 0.05 &&
                            el.offsetWidth > window.innerWidth * 0.6) {
                            e.stopPropagation();
                            e.preventDefault();
                            if (el.parentNode) el.parentNode.removeChild(el);
                        }
                    }, true);
                })();