# Povești de utilizator

Aplicația nu are login. Persoana (de exemplu, cine a plătit) se alege dintr-o listă.

## US1. Utilizatori

Ca organizator, vreau să gestionez utilizatorii, ca să îi pot adăuga în excursii.

Criterii de acceptare:

- Pot lista, adăuga, modifica și șterge utilizatori.
- Prenumele, numele și un email valid sunt obligatorii.
- Același email nu poate fi folosit de două ori, nici cu majuscule sau spații în plus.
- Un utilizator care participă la o excursie nu poate fi șters.

## US2. Excursii

Ca organizator, vreau să gestionez excursiile, ca să țin separat cheltuielile fiecăreia.

Criterii de acceptare:

- O excursie are denumire, destinație, perioadă și o singură monedă (RON, EUR, USD sau GBP).
- Data de sfârșit nu poate fi înaintea datei de început, iar perioada nu poate lăsa un eveniment în afara ei.
- Moneda nu mai poate fi schimbată după ce există cheltuieli sau plăți.
- Ștergerea cere confirmare și șterge și participanții, cheltuielile, evenimentele și plățile excursiei.

## US3. Participanți

Ca organizator, vreau să aleg cine participă la o excursie, ca să împart cheltuielile doar între ei.

Criterii de acceptare:

- Adaug participanți dintr-o listă cu utilizatorii care nu sunt încă în excursie.
- Același utilizator nu poate fi adăugat de două ori.
- Un participant care apare în cheltuieli sau plăți nu poate fi scos.

## US4. Cheltuială împărțită egal

Ca participant, vreau să adaug o cheltuială împărțită egal, ca fiecare să își plătească partea.

Criterii de acceptare:

- Completez descrierea, suma (mai mare decât 0, cu cel mult 2 zecimale), data și cine a plătit.
- Aleg cel puțin un participant. La adăugare, toți sunt bifați.
- Părțile dau exact totalul. Banii rămași din rotunjire se dau câte unul, în ordinea listei de participanți.
- Pot lista, modifica și șterge cheltuielile excursiei.

## US5. Cheltuială pe sume exacte sau pe procente

Ca participant, vreau să împart o cheltuială pe sume sau pe procente, ca fiecare să plătească cât a consumat.

Criterii de acceptare:

- Fiecare participant bifat are o valoare mai mare decât 0, cu cel mult 2 zecimale.
- La sume exacte, sumele trebuie să dea exact totalul.
- La procente, procentele trebuie să dea exact 100, iar sumele rezultate dau exact totalul.
- Dacă o regulă este încălcată, formularul arată mesajul și păstrează datele introduse.

## US6. Evenimente de grup

Ca participant, vreau să planific evenimentele excursiei, ca grupul să știe când și unde ne întâlnim.

Criterii de acceptare:

- Pot lista, adăuga, modifica și șterge evenimente cu titlu, loc, dată și oră.
- Data evenimentului trebuie să fie în intervalul excursiei.
- Costul estimat este opțional și nu intră în solduri.
- Lista este cronologică și arată totalul estimat.

## US7. Solduri simplificate

Ca participant, vreau să văd soldurile și plățile propuse, ca să achităm datoriile din cât mai puține plăți.

Criterii de acceptare:

- Fiecare participant apare cu „are de primit”, „datorează” sau „achitat”.
- Aplicația propune plăți de la datornici la creditori, care aduc toate soldurile la zero.
- Pentru n persoane sunt cel mult n−1 plăți. Nu este garantat numărul minim absolut.

## US8. Achitarea datoriilor

Ca participant, vreau să marchez o plată ca „Achitat”, ca soldurile să rămână corecte.

Criterii de acceptare:

- Butonul „Achitat” înregistrează suma propusă, iar soldurile se recalculează.
- O plată care nu mai este propusă (de exemplu, la al doilea clic) este refuzată.
- Văd istoricul plăților și pot anula o plată, după confirmare.
