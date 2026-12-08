(function(){
                    if (location.hostname.indexOf('youtube.com') === -1) return;
                    var obs = new MutationObserver(function(){
                        var c = document.getElementById('cinematics');
                        if (c && c.parentNode) c.parentNode.removeChild(c);
                    });
                    obs.observe(document.documentElement, { childList: true, subtree: true });
                })();