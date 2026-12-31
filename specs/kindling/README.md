# Kindling grammar, version 1

Status: **draft until gate G2**, when it freezes with Protocol v1. Version 0 was normative for
Phase 0 and settled the structure subset; version 1 adds what Phase 0 kept as text: expressions,
statements, tests, the type rules and context values. The design reasoning is in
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
  it still separates statements.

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
param       = "param" , ident , ":" , type , [ "=" , expression ] ;
input       = "input" , ident , ":" , type , [ "=" , expression ] ;
output      = "output" , ident , ":" , type , [ "=" , expression ] ;
provide     = "provide" , contextName , ":" , type , "=" , expression ;
event       = "event" , ident , [ "(" , [ ident , ":" , type , { "," , ident , ":" , type } ] , ")" ] ;
state       = "state" , ident , ":" , type , [ "(" , "sync" , ":" , syncClass , ")" ] , [ "=" , expression ] ;
signal      = "signal" , ident , ":" , type , "=" , expression ;
drive       = "drive" , propertyPath , ":=" , expression ;
handler     = "on" , sourceEvent , [ "(" , ident , ")" ] , [ "when" , expression ] , "->" , body ;
fun         = "fun" , ident , [ "(" , [ ident , { "," , ident } ] , ")" ] , body ;
test        = "test" , string , "{" , { given | when | expect } , "}" ;
shape       = "shape" , [ "(" , [ ident , { "," , ident } ] , ")" ] , "{" , { shapeLine } , "}" ;

type        = TypeName , { "." , TypeName } ;              (* from the type catalogue below *)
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
primary     = literal | "none" | "use" , contextName
            | ident , [ "(" , [ arguments ] , ")" ]                       (* a name, a function, an event *)
            | TypeName , "." , ident , [ "(" , [ arguments ] , ")" ]       (* Component.field, Type.event *)
            | "(" , expression , ")" ;
literal     = number , [ unit ] | string | colour | "true" | "false" ;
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
declare     = "var" , ident , [ ":" , type ] , ( ":=" | "=" ) , expression ;   (* a local of the body: typed by its value, or as written *)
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

The type catalogue is the schema's field types plus two Kindling names:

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
| `bad-duplicate.kindling` | A duplicate name: an error naming both lines. |
| `bad-keyword.kindling` | A keyword used as a value name. |
| `bad-drive.kindling` | A drive whose target is not a property path. |
| `bad-expression.kindling` | Expressions that do not parse, with the span of each fault. |

A vector passes when `print(parse(source))` equals the `printed` member and the parse result
equals the `model` member (or the error equals the `error` member).

## What is still open

Collection types with declared merge semantics (lists, arrays, dictionaries and bags), bindings
between Embers, and a pack's members arrive in the rest of Phase 1. Each is added to this grammar
without moving what is above.

A context name is a string, not yet a stable id. The default scopes `world`, `body` and
`personal` are the first segment of a name and nothing more, and an entity cannot be reparented
yet, so a use never moves for that reason.

A handler whose sibling appears after the Ember attached stays dormant until the Ember attaches
again. An unhandled error reaches the chronicle and the status, not yet its owner's feed.
