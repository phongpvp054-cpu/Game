var b = studio.project.lookup("bank:/Master");
console.log("BANK=" + b);
if (b) b.relationships.dump();
var events = studio.project.model.Event.findInstances();
console.log("EVENT_COUNT=" + events.length);
for (var i = 0; i < Math.min(events.length, 3); ++i) {
    console.log("EVENT_" + i + "=" + events[i].name);
    events[i].relationships.dump();
}
