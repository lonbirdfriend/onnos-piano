// Läuft vor dem ersten Bild: Kann der Browser 3D? Eigene Datei, weil die Seite keine eingebetteten Skripte zulässt
try{var d=document,q=d.createElement('canvas').getContext('webgl2');if(q&&!/[?&]ohne3d/.test(location.search))d.documentElement.className='welt'}catch(e){}
