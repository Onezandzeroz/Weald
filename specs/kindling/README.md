# Kindling grammar, version 1

Status: **draft until gate G2**, when it freezes with Protocol v1. Version 0 was normative for
Phase 0 and settled the structure subset; version 1 adds what Phase 0 kept as text: expressions,
statements, tests, the type rules, context values and collections. The design reasoning is in
[`docs/03-architecture/03-behaviour-system.md`](../../docs/03-architecture/03-behaviour-system.md)
and decision [0004](../../docs/06-decisions/0004-behaviours-as-typed-ports-with-text-duality.md);
this document is the grammar.

Kindling is the canonical text form of an Ember. It is a printer and a parser for one model, so
the same Ember is a graph in VR, text in Studio and an input to a model, and none of the three can
drift from the others. The graph is generated from the model, never the other way round.

## Lexical rules

- Source is UTF-8. Lines end in `\n`; a printer never emits `\r`.
- Comments start with `//` and run to the end of the line. They are **annotations**: preserved
  through a parse and print, attached to the declaration that follows.
- Identifiers: `[a-z][A-Za-z0-9_]*` for values, ports and functions (lowerCamel); `[A-Z][A-Za-z0-9_]*`
  for Ember names and types (UpperCamel); `[a-z][a-z0-9]*(\.[a-z][A-Za-z0-9]*)+` for a pack name.
- Keywords are reserved and lowercase:

  | Group | Words |
  |---|---|
  | Declarations | `ember pack param input output provide event state signal drive on fun test shape needs implements sync` |
  | Tests | `when given expect` |
  | Expressions | `true false none and or not if then else use` |
  | Statements | `while foreach in break continue try recover return var` |

- Literals: integers `42`, floats `0.6`, `1e-3`; `true false none`; strings `"..."` with `\"`,
  `\\`, `\n` and `\t`; durations `0.6 s`, `120 ms`; angles `95 deg`, `1.5 rad`; colours `#rrggbb`
  and `#rrggbbaa`. A unit follows its number, with or without a space.
- White space is spaces and tabs and is not significant. **Indentation is not significant**: the
  printer indents two spaces for readers, and the parser ignores it.
- A newline ends a statement, except inside `( )` and `[ ]`, where it is white space. Inside `{ }`
  it still separates statements, except in a dictionary literal, which is written on one line.

## Grammar

EBNF. `{ }` is zero or more, `[ ]` is optional, terminals are quoted.

```ebnf
file        = pack , { ember } ;
pack        = "pack" , packName , "{" , "}" ;             (* a name; members come with Prototypes *)
ember       = "ember" , TypeName , "{" , { declaration } , "}" ;

declaration = needs | implements | param | input | output | provide | event
            | state | signal | drive | handler | fun | test | shape ;

needs       = "needs" , "[" , [ callName , { "," , callName } ] , "]" ;
implements  = "implements" , ifaceName , { "," , ifaceName } ;
param       = "param" , ident , ":" , type , [ attributes ] , [ "=" , expression ] ;
input       = "input" , ident , ":" , type , [ attributes ] , [ "=" , expression ] ;
output      = "output" , ident , ":" , type , [ attributes ] , [ "=" , expression ] ;
provide     = "provide" , contextName , ":" , type , "=" , expression ;
event       = "event" , ident , [ "(" , [ parameter , { "," , parameter } ] , ")" ] ;
state       = "state" , ident , ":" , type , [ attributes ] , [ "=" , expression ] ;
signal      = "signal" , ident , ":" , type , "=" , expression ;
drive       = "drive" , propertyPath , ":=" , expression ;
handler     = "on" , sourceEvent , [ "(" , ident , ")" ] , [ "when" , expression ] , "->" , body ;
fun         = "fun" , ident , [ "(" , [ parameter , { "," , parameter } ] , ")" ] , body ;
test        = "test" , string , "{" , { given | when | expect } , "}" ;
shape       = "shape" , [ "(" , [ ident , { "," , ident } ] , ")" ] , "{" , { shapeLine } , "}" ;

attributes  = "(" , attribute , { "," , attribute } , ")" ;
attribute   = "sync" , ":" , syncClass                        (* on a state only *)
            | "max" , ":" , integer | "bytes" , ":" , integer ;   (* on a collection only *)
parameter   = ident , [ ":" , type ] ;                        (* untyped: the type of its first use *)

type        = TypeName , [ "(" , type , { "," , type } , ")" ] , { "." , TypeName } ;   (* from the catalogue below; List(Int), Dictionary(String, Float) *)
syncClass   = "local" | "owner" | "keeper" | "stream" ;
propertyPath = ident , "." , ident , { "." , ident } ;     (* Component.field, or entity.field *)
sourceEvent = ( TypeName , "." ) , ident ;                 (* Knock.pressed, or a local event *)
contextName = ident , { "." , ident } ;                     (* dotted lowerCamel: outfit.accent, world.rules.maxSpeed *)

(* Expressions, loosest binding first. *)
expression  = conditional ;
conditional = or , [ "?" , expression , ":" , conditional ] ;   (* c ? a : b binds loosest of all *)
or          = and , { "or" , and } ;
and         = not , { "and" , not } ;
not         = "not" , not | "!" , not | comparison ;
comparison  = sum , [ compareOp , sum ] ;                  (* ( "==" | "!=" | "<" | ">" | "<=" | ">=" ); not chainable *)
sum         = product , { ( "+" | "-" ) , product } ;
product     = unary , { ( "*" | "/" | "%" ) , unary } ;
unary       = "-" , unary | postfix ;
postfix     = primary , { "." , ident , [ "(" , [ arguments ] , ")" ] } ;   (* x.y and x.y(z) *)
primary     = literal | "none" | "use" , contextName | list | dictionary
            | ident , [ "(" , [ arguments ] , ")" ]                       (* a name, a function, an event *)
            | TypeName , "." , ident , [ "(" , [ arguments ] , ")" ]       (* Component.field, Type.event *)
            | "(" , expression , ")" ;
literal     = number , [ unit ] | string | colour | "true" | "false" ;
list        = "[" , [ expression , { "," , expression } ] , "]" ;                 (* a list or an array literal *)
dictionary  = "{" , [ string , ":" , expression , { "," , string , ":" , expression } ] , "}" ;   (* string keys, on one line *)
number      = digits , [ "." , digits ] , [ ( "e" | "E" ) , [ "+" | "-" ] , digits ] ;
unit        = "deg" | "rad" | "s" | "ms" ;
arguments   = expression , { "," , expression } ;

(* Bodies and statements. *)
body        = block | statementList ;
block       = "{" , { statement } , "}" ;
statementList = statement , { separator , statement } ;     (* an arrow body; one statement per line *)
separator   = newline | ";" ;
statement   = if | while | foreach | try | return | break | continue | declare | write | call ;
if          = "if" , expression , ( block , [ "else" , ( if | block ) ] | "then" , statement , [ "else" , statement ] ) ;
while       = "while" , expression , block ;
foreach     = "foreach" , ident , "in" , expression , block ;
try         = "try" , block , "recover" , "(" , ident , ")" , block ;
return      = "return" , [ expression ] ;
declare     = "var" , ident , [ ":" , type ] , ":=" , expression ;   (* a local of the body: typed by its value, or as written when the type is there, where "=" is also taken *)
write       = lvalue , ":=" , expression ;
call        = ( ident | propertyPath ) , "(" , [ arguments ] , ")" ;
lvalue      = ident | propertyPath ;                        (* state, an output, a local, or status *)

(* Tests. *)
given       = "given" , contextName , "=" , expression , { "," , contextName , "=" , expression } ;   (* a param, input or state by name; a context value by a dotted name *)
when        = "when"  , call ;                              (* an event with arguments, a function, or advance(duration) *)
expect      = "expect" , expression , { "," , expression } ; (* an expression, or an event that must have been emitted *)
```

## What each declaration means

| Declaration | Becomes |
|---|---|
| `param` | A field with `replication: lww`, settable per instance. The default is the expression. |
| `input` | A field bound by the parent. |
| `output` | A field the Ember writes. |
| `provide` | A context value the Ember gives to what hangs under its entity. Derived like an output, posted to the entity whenever it changes. |
| `event` | An event port with the named parameters. |
| `state` | A field with the sync class as its replication policy: `local` none, `owner` lww, `keeper` keeper, `stream` stream. Default `local`. |
| `(max: N, bytes: M)` | The budget of a declared collection, as the collections section describes. On any other value it is an error. |
| `signal` | Derived. Not stored, not replicated. A node in the reactive graph. |
| `drive` | A declaration that this Ember writes one property. The only way logic writes a property. |
| `on` | A handler: a source event, an optional guard, and a body. |
| `fun` | A function local to the Ember. It never leaves the Ember. |
| `test` | A fixture that runs in Studio, in a headless host and in CI. |
| `shape` | A Chisel script whose parameters are Kindling values. |

An Ember with a body compiles to a component schema: each `param`, `input`, `state` and `output`
is a field carrying its policy, and each `event` is an event of the schema. It registers like any
component, so it attaches, replicates and appears to Threshold, or goes dormant when this build
does not know it. `status` is an implicit writable of type `String` on every Ember; it starts
empty, may not be declared, and an unhandled error lands on it and in the chronicle, once for each
distinct message.

`needs` names what the Ember calls outside itself: engine calls such as `audio.play`, or scopes of
the kernel's catalogue such as `create.promote`. An engine call is met unless the world withholds
it; a scope is met when the resident attaching the Ember holds it. An Ember with an unmet need
attaches dormant, with the typed error `PermissionDenied` on record and in the chronicle, and
nothing in it runs until the need is met.

A **context value** is typed data an entity gives to what hangs under it. `provide outfit.accent:
Color = #2a4d69` declares one: it is derived like an output and lands on the Ember's own entity
through the front door whenever it changes. `use outfit.accent` reads one from the nearest entity
above the Ember's own that provides the name, itself first. A use names no type of its own: it
takes the type of the place it is written, `signal accent: Color = use outfit.accent`, the way a
function's parameter takes the type of its first use. A use is one graph edge: a change in the
provider's context re-evaluates what reads it once, and an idle tick costs nothing. When a
provider appears, moves or disappears, the binding settles in the tick the change lands. A use
with no provider is the typed error `ContextMissing` (`context.missing`): what reads it waits,
the error is on the Ember's dormant list and in the chronicle, and a body that reads it raises
the same error, which a `recover` catches. A provider that gives another type than the Ember
reads it at is `ValidationFailed`, naming both. An entity whose `contextClosed` field is true is
a **closed scope**: the walk ends after its own values, so it hides what is above it from
everything under it, and from itself. A default that reads a use is evaluated once, when the
Ember attaches, and is left at zero when nothing provides the name then. The design is in
[the values document](../../docs/03-architecture/12-values-bridges-and-extensions.md#context-values).

## Types with units

The type catalogue is the schema's field types, two Kindling names, and four collections that each take an element type:

| Kindling | Schema type | Notes |
|---|---|---|
| `Bool` | `bool` | |
| `Int` | `int` | 64-bit |
| `Float` | `float` | 64-bit |
| `String` | `string` | |
| `Color` | `color` | |
| `Vector` | `vector` | `x`, `y`, `z` readable |
| `Quaternion` | `quaternion` | |
| `Angle` | `angle` | radians in the value; written `95 deg` or `1.5 rad` |
| `Duration` | `duration` | seconds; written `0.6 s` or `120 ms` |
| `Time` | `time` | seconds since the session started |
| `Resident` | `ref(resident)` | a human or an agent in the session; `none` allowed |
| `List(T)` | `list(T)` | Items in order. Merges per item. |
| `Array(T)` | `array(T)` | Items in order, written whole. Merges as a whole. |
| `Dictionary(String, T)` | `map(string, T)` | String keys. Merges per key. |
| `Bag(T)` | `bag(T)` | Items, each under an id minted as it is added, so equal items stay distinct. Merges per item. |

A type is **numeric** if it is `Int`, `Float`, `Angle`, `Duration` or `Time`. A **unit type** is
`Angle`, `Duration` or `Time`: a `Float` that carries what it measures. Arithmetic is checked at
compile time, and every failure names both spans.

| Operands | Result |
|---|---|
| `Int` with `Int`, `+ - * / %` | `Int` |
| `Float` with `Float` (either may be an `Int` literal or value) | `Float` |
| unit type `T` with `T`, `+ -` | `T` |
| unit type `T` with `Float`, `*` or `/`, in either order | `T` |
| unit type `T` with `T`, `/` | `Float` |
| `Duration` with `Time`, `+`, in either order; `Time - Duration` | `Time` |
| `Time - Time` | `Duration` |
| `Angle` with `Angle`, `*`; any other mixing of unit types | **error** |
| `String` with `String`, `+` | `String` (concatenation) |
| `Vector` with `Vector`, `+ -`; `Vector` with `Float`, `* /`, in either order | `Vector` |
| `Color` with `Color`, `+ - *`; with `Float`, `*` | `Color` |
| anything else | **error** |

So `t * openAngle` is an `Angle` when `t` is a `Float`, and `openAngle * openAngle` is an error
naming the two spans. Comparisons `==` and `!=` take two values of one type, except that `Int`
and `Float` compare with each other and any reference compares with `none`; `< > <= >=` take two
values of one numeric type, or two strings in ordinal order. All comparisons give `Bool`.
`and`, `or` and `not` take `Bool` and give `Bool`, and `and` and `or` short-circuit.
`c ? a : b` takes a `Bool` and two values of one type; `Int` and `Float` branches give `Float`.
`-x` takes any numeric type and keeps it. `/` and `%` by zero are checked at run time, not at
compile time.

An `Int` goes wherever a `Float` is wanted: `smooth(open ? 1 : 0, openTime)` passes an `Int`
expression where `smooth` reads a `Float`, and `param brightness: Float = 1` is well formed.

## Collections

A list literal is `[1, 2, 3]` and a dictionary literal is `{"bolt": 0.5, "nut": 0.25}`. A literal
is typed by the place it is written: in `state items: List(Int) = [1, 2]` the items are `Int`s,
and an `Int` item where a `Float` element is declared is converted, as anywhere else. Where no
place types it, as a local's first value, the items show the type and must be of one kind, with
`Int`s and `Float`s read as `Float`s: `var mixed := [1, "two"]` is an error naming both. An empty
literal is written where the type is declared, and is an error elsewhere: `var empty := []` names
nothing. A dictionary literal keys each value once, with strings. **A bag has no literal**: its
ids are minted as items are added, so it is declared with no default for an empty bag and grows
through `add`.

Each collection merges as it declares, so two writers to one field both land:

| Collection | An item change | Two writers |
|---|---|---|
| `List` | an item appended, inserted, replaced or removed at an index | each other's appends land one after the other; a replaced or removed item is the last write at that index |
| `Dictionary` | a key set or removed | each key settles by its last editor, and a key removed by both is gone |
| `Bag` | an item set or removed under its id | each other's items land, under their own ids |
| `Array` | none: it is written whole | the last writer wins |

A handler's write to a list, a dictionary or a bag lands through the front door as the changes to
its items, taken against the value the body read, so another writer's changes in the same tick
land too. An output or a drive is the value derived from what it reads: it replaces whatever else
landed in its field. The merge holds within a layer now; carrying it across the wire comes with
replication v1.

**A bag's ids** are minted by the writer that adds the item: an Ember mints `{component}#{n}` from
its own count, so its ids repeat exactly on a replay, and no two writers mint the same one. Two
equal items in one bag are two entries.

**A budget** is declared on any collection, `(max: 64)` for the most items and `(bytes: 1024)`
for the most bytes in the kernel's count, and either may stand alone. A collection with no declared
budget takes 1,024 items and 65,536 bytes, and a declared count leaves the byte budget at that
default. A write over the budget is `BudgetExceeded`, with the budget, the actual count and its
unit in the details: in a body it lands on the status before anything is written, and at the front
door the change is refused. The kernel's byte count is eight for a number, one for a `Bool`, a
string's UTF-8 length, 16 for a colour or a reference, 24 for a vector, 32 for a quaternion, and
for a collection eight and the count of each item, plus a keyed entry's key.

`foreach x in c` gives the items of a list or an array in order, and the keys of a dictionary in
entry order or of a bag in id order; `getKey(c, key)` reads the value. `break` and `continue`
apply to it as to `while`. A function's parameter may name its type instead of taking it from its
first use, which is how a parameter is read by `foreach` before any use shows what it holds:
`fun tally(xs: List(Int)) -> Int`. A typed parameter gives its type to each argument.

## Names

A bare name reads a param, an input, a state, a signal or a function's parameter of the same
Ember. Any other bare name is an error with the span of the read.

A capitalised name followed by `.` names something outside the Ember, in `Component.field`,
`Type.event` or `Entity.field`:

- **A sibling component**, resolved by its schema's short name: `Knock.pressed` is the `Pressed`
  event of the `Knock` component on the same entity. If more than one matches, that is an error
  naming the candidates.
- **A direct child entity**, resolved by name: `Leaf.rotation` is the `rotation` field of the
  entity called `Leaf` under this Ember's entity. If more than one child has the name, that is
  an error naming the candidates.

A name that matches nothing yet is a **dormant dependency**: the Ember compiles, reports the
typed error `Dormant` for that read, and takes no part in simulation until the target appears.
An event of a component is lowerCamelCase, as every port is: `Knock.pressed`, and
`Proximity.residentLeft`.
`x.y` on a reference reads its field (`who.displayName`); `x.y` on a vector, quaternion or
colour reads a component (`position.y`), and on an error reads its `code` or `message`.

`use name` reads a context value provided by an ancestor, as the declarations section describes.

## Built-ins

The kernel emits the catalogue of built-ins with the schema pack, so Studio, the language server
and Forge all read the same list. Version 1 has:

| Built-in | Type | Meaning |
|---|---|---|
| `smooth(x, over)` | `Float` or `Angle`, `Duration` → the type of `x` | Follows `x` with a smooth ease: when `x` changes, the output leaves its present value and reaches the new one after `over` of virtual time along a cubic ease. A change on the way restarts the ease from the present value. |
| `previous(x)` | any → the type of `x` | The value `x` had at the end of the previous tick; `x`'s initial value on the first tick. |
| `delay(x, by)` | any, `Duration` → the type of `x` | The value `x` had `by` ago, to the nearest tick; `x`'s initial value until then. |
| `sample(x)` | any → the type of `x` | The value `x` has when the reader evaluates, with no dependency: a change in `x` alone does not re-evaluate the reader. |
| `abs(x)`, `floor(x)`, `ceil(x)`, `round(x)`, `sqrt(x)` | numeric → `Int` for `floor`, `ceil`, `round`; else the type of `x` (`sqrt` gives `Float`) | |
| `min(a, b)`, `max(a, b)`, `clamp(x, low, high)` | numeric of one type → that type | |
| `lerp(a, b, t)` | `Float`, `Float`, `Float` → `Float` | |
| `now()` | → `Time` | The session's virtual clock. |
| `vec(x, y, z)`, `color(r, g, b, a)` | `Float`s → `Vector`, `Color` | |
| `log(message)` | `String` → nothing | A line in the host's log and the chronicle. |
| `advance(by)` | `Duration` → nothing | In a test's `when` only: runs the tick loop for `by`. In a body it is an error. |
| `"a" + b` | `String`, `String` → `String` | Joins two strings. |
| `count(c)` | collection → `Int` | The items of a list, array or bag; the entries of a dictionary. |
| `contains(c, x)` | collection, an item or a key → `Bool` | Whether the item is there; for a dictionary or a bag, whether the key is. |
| `pick(c, i)` | collection, `Int` → the element type; `String` for a dictionary or a bag | The item at `i`, or the key at `i` in entry or id order. Outside the collection is a run-time error. |
| `getKey(c, k)` | dictionary or bag, `String` → the element type | The value under `k`. No such key is a run-time error. |
| `setKey(c, k, v)` | dictionary or bag, `String`, element → the type of `c` | `c` with `k` set to `v`; a new key goes last. |
| `removeKey(c, k)` | dictionary or bag, `String` → the type of `c` | `c` without `k`; `c` itself when `k` is not there. |
| `indexOf(c, x)` | list, array or set, item → `Int` | The first place of `x`, or -1. |
| `add(c, x)` | list, array, set or bag, item → the type of `c` | `c` with `x` appended. A bag mints an id for `x`. A dictionary takes `setKey`. |
| `insertAt(c, i, x)` | list or array, `Int`, item → the type of `c` | `c` with `x` at `i`; the count appends. |
| `setAt(c, i, x)` | list or array, `Int`, item → the type of `c` | `c` with `x` in place of the item at `i`. |
| `removeAt(c, i)` | list or array, `Int` → the type of `c` | `c` without the item at `i`. |
| `remove(c, x)` | list, array or set, item → the type of `c` | `c` without its first `x`; `c` itself when `x` is not there. |
| `clear(c)` | collection → the type of `c` | `c` with nothing in it. |

The collection built-ins give a new value and write nothing: `items := add(items, n)` is the
whole of the write. An index outside the collection is `ExecutionError` at run time, with the
index and the count in the message.

The first four are the **delay primitives**: the only reads that let a signal cycle compile.
`previous`, `delay` and `sample` break a cycle because their reader is not re-evaluated when the
read changes; `smooth` breaks one because it holds state of its own and moves a step per tick. A
cycle through none of them is the typed error `CycleDetected`, naming the signals on the cycle and
the line of each.

## Rules the parser and the checker enforce

1. Names are unique within an Ember across params, inputs, outputs, state, signals, events and
   functions. A duplicate is an error naming both lines.
2. A bare name in an expression is declared in the same Ember. An unknown name is an error with
   the span of the read.
3. A `drive` target is `Component.field` or `entity.field`. Driving anything else is an error.
   The expression's type is the target's type, or converts to it: an `Angle` drives a
   `quaternion` as a turn about the up axis.
4. A `state` with `sync: owner` or `sync: keeper` carries any type. `stream` requires a numeric,
   `Vector` or `Quaternion` type.
5. A signal cycle without a delay primitive is an error.
6. The Ember's name together with its pack is a schema name: `pack hearth.doors` and
   `ember Door` give `hearth.doors.Door`. A name that does not fit the schema name pattern is an
   error at the `ember` line.
7. Only a `drive` writes a property. A handler or function writes state, an output, `status` or
   a local of its own Ember: a parameter, a caught error, or a name declared with `var`. A write
   to any other name is an error with the span of the write.
8. A handler's parameter takes the type of its event's parameter. A function's parameter takes
   the type of its first use. A parameter used at two types is an error naming both. A parameter
   whose type no use shows is an error, except a handler's on a sibling's event, which takes the
   event's type when the Ember attaches.
9. A call is a function of the Ember, an event emission, or a built-in. Anything else is an
   error with the span of the call.
10. A signal, an output, a drive, a default or a guard calls only a function that writes nothing
    and emits nothing, counting the functions it calls.
11. A handler on one of the Ember's own events needs the event declared. A handler on a sibling's
    event binds when the Ember attaches; a sibling that is not there yet is a dormant dependency,
    and the rest of the Ember runs.
12. Fuel is 10,000 instructions per Ember per tick, checked at every instruction. An Ember that
    spends it stops with `FuelExhausted`, which no recover block catches. Functions nest at most
    64 deep, and an Ember emits at most 64 events in a tick.
13. A context name is dotted lowerCamel, such as `outfit.accent`. A `provide` or a `use` with
    another name is an error at its span. A `provide` is typed like a declared value, may not be
    `Raw`, and a name is provided once.
14. A use is typed by the place it is written. A use read at two types is an error naming both,
    and a use nothing types is an error at its span. A use of a name the Ember itself provides is
    read at the type it provides it.
15. A use with no provider is `ContextMissing`, a dormant dependency: what reads it does not run
    and the rest of the Ember runs. It binds when a provider appears.
16. Nothing runs on a value that is not there. A chunk that reads an unbound use, or a signal
    whose last evaluation failed, fails with a typed error that carries the cause.
17. A list literal is typed by its place, or by items of one kind. An empty literal outside a
    declared place is an error, a dictionary literal keys each value once with strings, and a bag
    has no literal.
18. A collection built-in takes the kinds it names: `pick` any collection, `getKey`, `setKey` and
    `removeKey` a dictionary or a bag, `indexOf`, `remove`, `insertAt`, `setAt` and `removeAt` a
    list or an array, and `add` any of them but a dictionary. Anything else is an error naming
    both, before the Ember runs.
19. Each collection merges as it declares: per item for a list, per key for a dictionary, per item
    under its id for a bag, and as a whole for an array. A handler's write to the first three
    lands as the changes to its items; an output or a drive is the derived value.
20. A budget is declared on a collection only. A write over it is `BudgetExceeded` before
    anything is written.
21. `foreach` reads a collection with an element type, or a dictionary or a bag for its keys.
    Anything else is an error at the collection's span.

## Tests

A `test` runs on a fresh instance of its Ember, with a world of its own:

- `given` sets params, inputs and state by name. A value of a name that is not settable is an
  error. A dotted name provides a context value on the Ember's entity, as an ancestor would:
  `given outfit.accent = #ff0000`. It is read at the type the Ember uses it, and the bindings
  settle at once.
- `when` fires an event (`Knock.pressed(alice)`), calls a function, or advances virtual time
  (`advance(0.6 s)`). Events from sibling components are fired by their short name, and the
  Ember's own events are fired by name as a function call is, written with its parentheses:
  `go()`. Every `when` runs one tick, so a handler's writes have landed by the next `expect`.
- `expect` holds expressions that must be true, and events that must have been emitted since the
  `when`, as a call: `onOpened(alice)`.

A fixture name such as `alice` is created by the type of the parameter it fills: a `Resident`
fixture is a resident joined to the test's world. A `test` passes when every `expect` holds after
every `when` before it; a failure names the test, the line and the values. `hearth kindling test`
runs the tests of a file headlessly.

## Canonical printer

The printer emits the same bytes for the same model every time. A model is any parse result.

- Indentation is two spaces. One declaration per line. No trailing spaces. One final newline.
- Declarations come in this order: `needs`, `implements`, `param`, `input`, `output`, `provide`,
  `event`, `state`, `signal`, `drive`, `on`, `fun`, `test`, `shape`. Within a kind, source order.
- A blank line separates kinds. None within a kind.
- Keywords are lowercase, followed by one space. `:` and `=` have one space on each side. A `,`
  is followed by one space and preceded by none.
- A list in `[ ]` or `( )` is `a, b, c`; an empty list is `[]` or `()`.
- Expressions and bodies are printed **verbatim** from the source, with the printer's
  indentation applied to each body line. Comments are printed on the line before the declaration
  they annotate, at the declaration's indentation.
- Numbers keep the form they were written in. `0.6` does not become `0.600`.
- A `state` with no sync class prints no `(sync: ...)`. A `param` with no default prints no `=`.
- An `event` with no parameters prints no `()`.
- Attributes print in one parenthesised group, in the order `sync`, `max`, `bytes`: `(max: 16,
  bytes: 1024)`. A declaration with none prints no group.
- A typed parameter prints `name: Type`, with the type's arguments as it is written:
  `fun tally(xs: List(Int))`.

Because bodies print verbatim, a version 1 parser reads the same declarations and fills in the
trees that version 0 kept as text, and every version 0 vector reproduces byte for byte.

## Errors

A parse failure is a typed error with the code `ValidationFailed`, the path `line:L column:C`,
and a message that quotes the token found and says what was expected. Parsing never throws for
bad input. A type or name failure from the checker carries the same path, and a message that
names both operands when two are involved.

## Vectors

Under [`vectors/`](vectors/), each file is a Kindling source; the expectations live beside them in
the test suite.

| File | Shows |
|---|---|
| `door.kindling` | The reference Ember: every declaration kind. |
| `minimal.kindling` | An Ember with one param. |
| `sync.kindling` | Every sync class on state. |
| `handlers.kindling` | Handlers with and without a guard; a function; a test. |
| `comments.kindling` | Comments as annotations, preserved through print. |
| `expressions.kindling` | Every operator, literal and precedence rule. |
| `statements.kindling` | Every statement form. |
| `context.kindling` | `provide` declarations, a dotted `use` and a dotted `given`, with a test. |
| `collections.kindling` | List, array, dictionary and bag declarations with literals and budgets, every collection built-in, a typed function parameter and a `foreach`, with tests. |
| `bad-duplicate.kindling` | A duplicate name: an error naming both lines. |
| `bad-keyword.kindling` | A keyword used as a value name. |
| `bad-drive.kindling` | A drive whose target is not a property path. |
| `bad-expression.kindling` | Expressions that do not parse, with the span of each fault. |

A vector passes when `print(parse(source))` equals the `printed` member and the parse result
equals the `model` member (or the error equals the `error` member).

## What is still open

Bindings between Embers and a pack's members arrive in the rest of Phase 1. Each is added to
this grammar without moving what is above.

A collection merges within a layer; its merge across the wire comes with replication v1. A
dictionary's keys are strings: integer keys, `isReadOnly`, `unpackPair`, `splitString` and
`joinString` are not here yet. Each collection built-in gives a new value, so a loop that adds
many items copies the list each time; a per-tick arena for collections is still to come. The
chronicle records an item change as the whole value before and after, so a change to a long
collection costs by its length.

A context name is a string, not yet a stable id. The default scopes `world`, `body` and
`personal` are the first segment of a name and nothing more, and an entity cannot be reparented
yet, so a use never moves for that reason.

A handler whose sibling appears after the Ember attached stays dormant until the Ember attaches
again. An unhandled error reaches the chronicle and the status, not yet its owner's feed.
