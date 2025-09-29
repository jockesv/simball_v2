
Översikt
I den här spelsimulatorn kan man välja instruktörer för de respektive lagen. Om du väljer datorstyrd så kommer laget styras av en inbyggd programmerad spelare. Väljer du att registrera ett nytt lag, skriver du in en url och väljer ladda för att hämta namn och färger för laget och då ser du också att du har kontakt. Lag som registreras sparas i aktuell webbläsare tillsvidare.

Bygga ett API
Allmänt
Om du vill programmera ett eget lag så får du bygga och publiera ett API. Detta API behöver ha 2 endpoints (setup (GET), update (POST)). En för att ge namn och färger för laget (setup) och en för att ge laget instruktioner (update). Tänk på att ställa in CORS så att denna simulator kan anropa API't.

Data
I kommunikationen med API't så får och ger API't data utifrån att det är hemmalag (spelar på vänster sida). Simulatorn spegelvänder datat i X-led automatiskt. Det kan vara lite missledande eftersom vänsterback/vänsterforward spelar på högersidan som bortalag men det påverkar ju in någon logik men kan vara bra att veta om man har olika spelstil på höger och vänster sida.

Enheter i datat är centimeter, sekunder och cm/s. Planen är 12000*9000 cm där övre vänstra hörnet är 0,0.

Resurser
Gränsnittet för ditt API hittar du här som en swagger: doc/Swagger.json.

Riktningen som en spelare kan skjuta är begränsad till 180 grader (så en spelare kan inte skjuta bakåt)
Hela fotbollsplanen har en sarg runt, som bollen studsar mot (det går inte att skjuta ut bollen).
Endpointen update anropas 4-5 ggr/sek.

Förslag, målvaktens default position ska alltid på den linje som bildas från bollen till centrum på målet.
Så fort motståndaren skjuter mot vårt mål, så ska bollens riktningsvektor räknas ut och användas, och målvakten ska ställa sig längs den vektorn, för att effektivt kunna stoppa bollen.
Om målvakten står i rätt position, så kan den intercepta längs linjen och möta bollen, för att snabbare kunna skjuta bort den.

Alla skott som skjuts (oavsett om det är en passning eller skott mot mål) så måste dels 180 graders begränsningen i skottriktning beaktas  samt motståndarnas position, så att man inte passar en motståndare.

Väldigt centralt är att när bollen är i rullning (oavsett om det är motståndaren som skjuter eller om det är en pass), att beräkna bollens vektor, så att den går att stoppa (om det är motståndaren som skjuter), eller ta emot om det är en pass.

Ta fram en implementations plan hur en sådan här AI-spelare skulle kunna utvecklas.
Beskriv logik och mekanismer.