// Läuft vor dem ersten Bild: Kann der Browser 3D? Eigene Datei, weil die Seite keine eingebetteten Skripte zulässt
try{if(window.WebGL2RenderingContext&&!/[?&]ohne3d/.test(location.search))document.documentElement.className='welt'}catch(e){}
