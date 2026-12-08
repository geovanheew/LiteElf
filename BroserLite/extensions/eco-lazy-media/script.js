(function(){
                    function optimizeImgs() {
                        var imgs = document.getElementsByTagName('img');
                        for (var i = 0; i < imgs.length; i++) {
                            if (!imgs[i].getAttribute('loading')) imgs[i].setAttribute('loading', 'lazy');
                            if (!imgs[i].getAttribute('decoding')) imgs[i].setAttribute('decoding', 'async');
                        }
                    }
                    document.addEventListener('DOMContentLoaded', optimizeImgs);
                })();